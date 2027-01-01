namespace Icod.Expressions.Pcre;

// At the visible end even a non-nullable pattern can report a partial from
// left context. PCRE2's anchored interpreter can reject that candidate first,
// using either a required initial code unit or a bitmap of possible starts.
// Keep those proofs independent. Null means the source shape is unqualified.
internal readonly record struct PcrePartialStartStudy( int? Literal, bool? Bitmap, bool Caseless = false ) {
	private const int NoLiteral = -1;
	private static readonly PcrePartialStartStudy Unfiltered = new( NoLiteral, false );
	private static readonly PcrePartialStartStudy BitmapOnly = new( NoLiteral, true );

	internal bool? RequiresUnit => Literal >= 0 || Bitmap == true ? true
		: Literal == NoLiteral && Bitmap == false ? false : null;

	// Called in the existing postorder walk. A group contributes its already
	// computed prefix without expanding its repetitions or revisiting its body.
	internal static PcrePartialStartStudy Analyze( PcreByteAlternatives body,
		IReadOnlyDictionary<PcreByteAlternatives, PcrePartialPlan> plans, bool utf, bool word, bool ucp,
		ref int remainingExpressionVisits, CancellationToken cancellationToken ) {
		var visits = remainingExpressionVisits;
		var result = default(PcrePartialStartStudy);
		for ( var index = 0; index < body.Branches.Count; index++ ) {
			cancellationToken.ThrowIfCancellationRequested();
			var next = Branch( body.Branches[index] );
			if ( index == 0 ) { result = next; continue; }
			var common = result.Literal == next.Literal && result.Caseless == next.Caseless
				? result.Literal : NoLiteral;
			if ( result.Literal != NoLiteral && next.Literal != NoLiteral
				&& ( result.Literal is null || next.Literal is null ) ) { common = null; }
			result = new( common, result.Bitmap & next.Bitmap, result.Caseless );
		}
		remainingExpressionVisits = visits;
		return result;

		PcrePartialStartStudy Branch( IReadOnlyList<PcreByteNode> branch ) {
			bool? bitmap = true;
			var optional = false;
			foreach ( var source in branch ) {
				cancellationToken.ThrowIfCancellationRequested();
				var node = source is PcreByteAtomic atomic ? atomic.Child : source;
				var repeat = node as PcreByteRepeat;
				if ( repeat is not null ) {
					if ( repeat.Maximum == 0 ) { return default; }
					node = repeat.Child;
				}
				// A boundary or ordinary caret is transparent to bitmap study.
				// Absolute start, search start and reset still permit a literal.
				switch ( node ) {
					case PcreByteWordBoundary or PcreByteAnchor { IsStart: true, IsLineBoundary: true }: continue;
					case PcreByteAnchor { IsStart: true } or PcreByteSearchStart or PcreByteMatchStartReset:
						bitmap = false;
						continue;
					case PcreByteLineAnchor { IsStart: true }: return default;
					case PcreByteAnchor { IsStart: false } or PcreByteLineAnchor { IsStart: false } or PcreByteEndBeforeFinalLf:
						return Unfiltered;
				}
				var group = node switch {
					PcreByteGroup capture => plans[capture.Body],
					PcreByteNoncapturingGroup nested => plans[nested.Body],
					_ => null
				};
				var first = group?.StartStudy ?? Atom( node, utf, word, ucp, ref visits, cancellationToken );
				bitmap &= first.Bitmap;
				// A group made entirely of zero-width nodes leaves the leading
				// literal unset. An optional consuming group rules it out.
				if ( group is { CanConsumeInput: false } ) { continue; }
				if ( repeat?.Minimum != 0 && group?.Nullable != true ) {
					return new( optional ? NoLiteral : first.Literal, bitmap, first.Caseless );
				}
				optional = true;
			}
			// A nullable group may contribute starting bits to a later required atom.
			return new( NoLiteral, bitmap );
		}
	}

	private static PcrePartialStartStudy Atom( PcreByteNode node, bool utf, bool word, bool ucp,
		ref int visits, CancellationToken cancellationToken ) {
		switch ( node ) {
			case PcreByteLiteral literal: return FirstLiteral( literal.Value );
			case PcreByteClass { CasePairLiteral: >= 0 } pair: return CasePair( pair.CasePairLiteral );
			case PcreByteClass { SourceLiteral: >= 0 } bytes: return FirstLiteral( bytes.SourceLiteral );
			case PcreByteClass bytes: return new( NoLiteral, bytes.StartBitmap );
			case PcreByteScalarSet { Source: PcreByteScalarSetSource.Literal } singleton:
				return singleton.Negated ? Unfiltered : FirstLiteral( singleton.SourceLiteral );
			case PcreByteScalarSet { CasePairLiteral: >= 0 } pair: return CasePair( pair.CasePairLiteral );
			case PcreByteScalarSet set:
				if ( !set.Predicates.IsEmpty ) { return default; }
				foreach ( var range in set.Ranges.Span ) {
					cancellationToken.ThrowIfCancellationRequested();
					if ( range.End > 127 ) { return default; }
				}
				return set.Ranges.IsEmpty ? default : BitmapOnly;
			case PcreByteScalarClass property:
				return property.Kind is PcreByteScalarClassKind.AsciiDigit or PcreByteScalarClassKind.AsciiWord
					or PcreByteScalarClassKind.AsciiSpace or PcreByteScalarClassKind.HorizontalSpace or PcreByteScalarClassKind.VerticalSpace
					? BitmapOnly : Unfiltered;
			case PcreByteScalarExpression expression:
				var unicodeFolding = utf || word && ucp;
				if ( !PcrePartialAdmission.HasOnlyAsciiRanges( expression, unicodeFolding, cancellationToken ) ) { return default; }
				return new( NoLiteral, !PcrePartialAdmission.ClassifyAllAnyExpression( expression, !word && !utf, unicodeFolding, ref visits, cancellationToken ) );
			case PcreByteNewlineSequence: return BitmapOnly;
			case PcreByteAny or PcreByteGrapheme: return Unfiltered;
			default: return default;
		}

		// The native two-letter shortcut excludes the multi-member Unicode
		// folds for K and S, even for a case-sensitive raw class.
		PcrePartialStartStudy CasePair( int value ) => !node.CaselessRestricted && value is 'K' or 'k' or 'S' or 's'
			? BitmapOnly : new( value, true, true );

		PcrePartialStartStudy FirstLiteral( int value ) {
			if ( node.Caseless && ( utf || ucp ) ) {
				if ( !node.CaselessRestricted && value is 'K' or 'k' or 'S' or 's' ) { return BitmapOnly; }
				if ( value > 127 ) { return new( null, true ); }
			}
			// A multi-unit first scalar can share its leading unit with another
			// branch. Keep that case distinct from exact ASCII first units.
			if ( !utf || value < 128 ) { return new( value, true, node.Caseless ); }
			if ( word ) { return new( value <= 0xffff ? value : 0xd800 + ( ( value - 0x10000 ) >> 10 ), true ); }
			Span<byte> encoded = stackalloc byte[4];
			PcreUtf8.EncodeCodePoint( value, encoded );
			return new( encoded[0], true );
		}
	}
}
