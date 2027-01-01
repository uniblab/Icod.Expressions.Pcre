using System.Globalization;
using System.Text;
using Icod.Expressions.Pcre;
using Xunit;

namespace Icod.Expressions.Tests.Pcre;

public sealed partial class PcreAnchorBoundaryPartialTests {
	public static IEnumerable<object[]> AnchoredStartCases() {
		var assembly = typeof( PcreAnchorBoundaryPartialTests ).Assembly;
		using var queries = new StreamReader( assembly.GetManifestResourceStream( "Icod.Expressions.Tests.Pcre.AnchoredStartQueries" )! );
		using var protocols = new StreamReader( assembly.GetManifestResourceStream( "Icod.Expressions.Tests.Pcre.AnchoredStartProtocols" )! );
		while ( queries.ReadLine() is { } query ) {
			yield return new object[] { query, protocols.ReadLine()! };
		}
		Assert.Null( protocols.ReadLine() );
	}

	[Theory]
	[MemberData( nameof( AnchoredStartCases ) )]
	public void AnchoredStartMatchesIndependentCAndNativeBridge( string query, string expected ) {
		var fields = query.Split( '|' );
		int Number( int index ) => Int32.Parse( fields[index], CultureInfo.InvariantCulture );
		var profile = Number( 1 );
		var encoding = profile < 2 ? Encoding.UTF8 : Encoding.BigEndianUnicode;
		string Decode( string hex ) => hex == "-" ? String.Empty : encoding.GetString( Convert.FromHexString( hex ) );
		var source = Decode( fields[6] );
		var flags = Number( 12 ) switch {
			0 => 0,
			8 => 1, // Caseless
			0x10000 => 8, // NoStartOptimize
			0x20000 => 128, // UCP
			_ => throw new InvalidOperationException( "Unexpected anchored study flags." )
		};
		Assert.Equal( Number( 2 ) == 0, source.StartsWith( "(*NO_JIT)", StringComparison.Ordinal ) );
		var native = Compare( source, Decode( fields[7] ), profile, Number( 5 ), flags,
			defaults: Number( 3 ), mask: Number( 4 ), start: Number( 8 ), jit: (uint)Number( 2 ) );
		Assert.Equal( expected, String.Concat( String.Join( "|", fields.Take( 6 ) ), "|", native.Protocol ) );
	}

	[Theory]
	[InlineData( 0 )][InlineData( 1 )][InlineData( 2 )][InlineData( 3 )]
	public void AnchoredStartKeepsSourceDistinctions( int profile ) {
		foreach ( var mode in new[] { 1, 2 } ) {
			foreach ( var source in new[] {
				@"\A[aA]", @"\A[kK]", @"\A[sS]", @"\Aa|(?i:a)", @"\A((?:\b)*)a", @"\A(\b)a",
				@"\Ba|b", @"a\B", @"\b", @"\A", @"\b(?:a|b)", @"\b\K(a)", @"\B(?:a|)b"
			} ) {
				foreach ( var flags in new[] { 0, 1, 128, 129 } ) {
					Compare( source, "", profile, mode, flags, mask: 1 );
					Compare( "(*NO_JIT)" + source, "", profile, mode, flags, defaults: 1 );
				}
			}
			Compare( @"\b[\p{L}a]", "", profile, mode, flags: 8, mask: 1 );
		}
	}

	[Fact]
	public void AnchoredStartValidatesLeftContextAndRespectsVisibleSlices() {
		const string Source = @"\b(a)X|(a)";
		var bytes = PcreByteCompiler.Compile( Encoding.UTF8.GetBytes( Source ), new() { Utf8 = true } ).Pattern!;
		var words = PcreWordSequenceCompiler.CompileSequence( Source.AsMemory(), new() { Utf16 = true } ).Pattern!;
		var anchored = Policy( 1 );
		foreach ( var mode in new[] { PcrePartialMode.Soft, PcrePartialMode.Hard } ) {
			var invalid = bytes.MatchPartial( new byte[] { 0xff }, mode, anchored, 1 );
			Assert.Equal( PcreByteDiagnosticCode.InvalidUtf8Subject, invalid.Diagnostic?.Code );
			Assert.Equal( 0, invalid.Diagnostic?.ByteOffset );
			Assert.Null( invalid.PartialRange );
			Assert.Null( invalid.Match );
			var malformed = words.MatchPartial( "\ud800".AsMemory(), mode, anchored, 1 );
			Assert.Equal( new PcreWordDiagnostic( PcreWordDiagnosticCode.InvalidUtf16Subject, 0 ), malformed.Diagnostic );
			Assert.Null( malformed.PartialRange );
			Assert.Null( malformed.Match );
			Assert.Equal( PcreByteDiagnosticCode.InvalidStartOffset, bytes.MatchPartial( "é"u8.ToArray(), mode, anchored, 1 ).Diagnostic?.Code );
			Assert.Equal( PcreWordDiagnosticCode.InvalidStartOffset, words.MatchPartial( "😀".AsMemory(), mode, anchored, 1 ).Diagnostic?.Code );

			var b = bytes.MatchPartial( new byte[] { 0xff, 97, 0xff }.AsMemory( 1, 1 ), mode, anchored );
			var w = words.MatchPartial( "\udfffax".AsMemory( 1, 1 ), mode, anchored );
			if ( mode == PcrePartialMode.Hard ) {
				Assert.Equal( PcrePartialMatchKind.Partial, b.Kind );
				Assert.Equal( PcrePartialMatchKind.Partial, w.Kind );
				Assert.Equal( new PcreByteCapture( 0, 1 ), b.PartialRange );
				Assert.Equal( new PcreWordCapture( 0, 1 ), w.PartialRange );
			} else {
				Assert.Equal( PcrePartialMatchKind.Complete, b.Kind );
				Assert.Equal( PcrePartialMatchKind.Complete, w.Kind );
				Assert.Null( b.Match!.Captures[1] );
				Assert.Null( w.Match!.Captures[1] );
				Assert.Equal( new PcreByteCapture( 0, 1 ), b.Match.Captures[2] );
				Assert.Equal( new PcreWordCapture( 0, 1 ), w.Match.Captures[2] );
			}
		}
	}

	[Fact]
	public void AnchoredStartRejectionStillChargesCandidateAndObservesCancellation() {
		var anchored = Policy( 1 );
		var data = "a"u8.ToArray();
		var source = "\\ba"u8.ToArray();
		foreach ( var mode in new[] { PcrePartialMode.Soft, PcrePartialMode.Hard } ) {
			var trace = new List<int>();
			var b = ByteOptions( 1, 0, false ) with { WorkObserver = trace.Add };
			var w = WordOptions( 3, 0, false ) with { WorkObserver = trace.Add };
			var bytes = PcreByteCompiler.Compile( source, b ).Pattern!;
			var words = PcreWordSequenceCompiler.CompileSequence( @"\ba".AsMemory(), w ).Pattern!;
			Assert.Equal( PcrePartialMatchKind.NoMatch, bytes.MatchPartial( data, mode, anchored, 1 ).Kind );
			var byteWork = trace.Count;
			trace.Clear();
			Assert.Equal( PcrePartialMatchKind.NoMatch, words.MatchPartial( "a".AsMemory(), mode, anchored, 1 ).Kind );
			var wordWork = trace.Count;
			using var cancelBytes = new CancellationTokenSource();
			using var cancelWords = new CancellationTokenSource();
			bytes = PcreByteCompiler.Compile( source, b with {
				MatchWorkLimit = byteWork, WorkObserver = n => { if ( n == byteWork ) { cancelBytes.Cancel(); } }
			} ).Pattern!;
			words = PcreWordSequenceCompiler.CompileSequence( @"\ba".AsMemory(), w with {
				MatchWorkLimit = wordWork, WorkObserver = n => { if ( n == wordWork ) { cancelWords.Cancel(); } }
			} ).Pattern!;
			Assert.Throws<OperationCanceledException>( () => bytes.MatchPartial( data, mode, anchored, 1, cancelBytes.Token ) );
			Assert.Throws<OperationCanceledException>( () => words.MatchPartial( "a".AsMemory(), mode, anchored, 1, cancelWords.Token ) );
			Assert.Equal( PcrePartialMatchKind.NoMatch, bytes.MatchPartial( data, mode, anchored, 1 ).Kind );
			Assert.Equal( PcrePartialMatchKind.NoMatch, words.MatchPartial( "a".AsMemory(), mode, anchored, 1 ).Kind );
			bytes = PcreByteCompiler.Compile( source, b with { MatchWorkLimit = byteWork - 1 } ).Pattern!;
			words = PcreWordSequenceCompiler.CompileSequence( @"\ba".AsMemory(), w with { MatchWorkLimit = wordWork - 1 } ).Pattern!;
			Assert.Equal( PcreByteDiagnosticCode.MatchWorkLimitExceeded, bytes.MatchPartial( data, mode, anchored, 1 ).Diagnostic?.Code );
			Assert.Equal( PcreWordDiagnosticCode.MatchWorkLimitExceeded, words.MatchPartial( "a".AsMemory(), mode, anchored, 1 ).Diagnostic?.Code );
		}
	}
}
