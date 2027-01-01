using System.Globalization;
using System.Text;
using Icod.Expressions.Pcre;
using Xunit;

namespace Icod.Expressions.Tests.Pcre;

public sealed partial class PcreAtomRepeatPartialTests {
	public static IEnumerable<object[]> ExtendedClassCases() {
		var assembly = typeof( PcreAtomRepeatPartialTests ).Assembly;
		using var queries = new StreamReader( assembly.GetManifestResourceStream( "Icod.Expressions.Tests.Pcre.ExtendedClassQueries" )! );
		using var protocols = new StreamReader( assembly.GetManifestResourceStream( "Icod.Expressions.Tests.Pcre.ExtendedClassProtocols" )! );
		while ( queries.ReadLine() is { } query ) {
			yield return new object[] { query, protocols.ReadLine()! };
		}
		Assert.Null( protocols.ReadLine() );
	}

	[Theory]
	[MemberData( nameof( ExtendedClassCases ) )]
	public void ExtendedClassRepeatsAgreeWithIndependentCAndNativeBridge( string query, string expected ) {
		var fields = query.Split( '|' );
		var profile = Int32.Parse( fields[1], CultureInfo.InvariantCulture );
		var jit = UInt32.Parse( fields[2], CultureInfo.InvariantCulture );
		var mode = Int32.Parse( fields[5], CultureInfo.InvariantCulture );
		var encoding = profile < 2 ? Encoding.UTF8 : Encoding.BigEndianUnicode;
		string Decode( string field ) => field == "-" ? String.Empty : encoding.GetString( Convert.FromHexString( field ) );
		var source = Decode( fields[6] );
		var subject = Decode( fields[7] );
		var start = Int32.Parse( fields[8], CultureInfo.InvariantCulture );
		var flags = fields[12] switch {
			"0" => 0,
			"134217728" => 256, // PCRE2_ALT_EXTENDED_CLASS
			_ => throw new InvalidOperationException( "Unexpected extended class flags." )
		};
		Assert.Equal( jit == 0, source.StartsWith( "(*NO_JIT)", StringComparison.Ordinal ) );
		var native = Compare( source, subject, profile, mode, flags, start: start, jit: jit );
		Assert.Equal( expected, String.Concat( String.Join( "|", fields.Take( 6 ) ), "|", native.Protocol ) );
	}

	[Theory]
	[InlineData( 0 )][InlineData( 1 )][InlineData( 2 )][InlineData( 3 )]
	public void ExtendedClassRepeatsRespectDispatchAndPolicy( int profile ) {
		foreach ( var mode in new[] { 1, 2 } ) {
			foreach ( var mask in new[] { 0, 1, 2, 4, 8 } ) {
				Compare( "(?[ [a] | ![a] ])*", "", profile, mode, mask: mask );
				Compare( "(?:[a-z&&[aeiou]])+X|(ae)", "zae", profile, mode, flags: 256, mask: mask, start: 1 );
			}
			Compare( "(?[ [a] | ![a] ]){0,2}", "a", profile, mode, mask: 1 );
			Compare( @"(?[ \p{L} | \P{L} ])*", "", profile, mode, mask: 1 );
			Compare( "(*NO_JIT)(*NO_START_OPT)(?[ [a] | [b] ])+", "ab", profile, mode );
			Compare( "(*NO_JIT)(*NO_START_OPT)(*script_run:(?[ [a] | [b] ])+)", "ab", profile, mode );
		}
	}

	[Fact]
	public void UnresolvedClassFoldingRequiresInterpreterBeforeSubjectAccess() {
		using var bytes = new Unreadable<byte>();
		using var words = new Unreadable<char>();
		foreach ( var profile in Enumerable.Range( 0, 4 ) ) {
			foreach ( var source in new[] { @"(?[ \p{L} | \P{L} ])*", "(?i)(?[ [k] | ![k] ])*", "(?i)(?[ [s] | ![s] ])*" } ) {
				var property = source.Contains( @"\p", StringComparison.Ordinal );
				var highMembers = property || ( profile & 1 ) != 0;
				var native = PcreNative16Oracle.ExecutePartial( Units( source, profile ), [], profile, 2 );
				Assert.Equal( highMembers ? "P" : "M", native.Kind );
				Assert.Equal( "0:0", native.Range );
				foreach ( var mode in new[] { 1, 2 } ) {
					Compare( "(*NO_JIT)" + source, "", profile, mode );
					Compare( source, "", profile, mode, mask: 1 );
					if ( !highMembers ) {
						Compare( source, "", profile, mode );
					} else if ( profile < 2 ) {
						var pattern = PcreByteCompiler.Compile( Encoding.UTF8.GetBytes( source ), ByteOptions( profile, 0, false ) ).Pattern!;
						var result = pattern.MatchPartial( bytes.View, (PcrePartialMode)mode );
						Assert.Equal( PcreByteDiagnosticCode.UnsupportedMatchMode, result.Diagnostic?.Code );
						Assert.Null( result.Match );
						Assert.Null( result.PartialRange );
					} else {
						var pattern = PcreWordSequenceCompiler.CompileSequence( source.AsMemory(), WordOptions( profile, 0, false ) ).Pattern!;
						var result = pattern.MatchPartial( words.View, (PcrePartialMode)mode );
						Assert.Equal( new PcreWordDiagnostic( PcreWordDiagnosticCode.UnsupportedMatchMode, 0 ), result.Diagnostic );
						Assert.Null( result.Match );
						Assert.Null( result.PartialRange );
					}
				}
			}
		}
	}

	[Fact]
	public void MalformedSubjectsAndSplitScalarsPrecedeExtendedClassFrontiers() {
		const string Source = "(?[ [a] | [b] ])+X|a";
		var bytes = PcreByteCompiler.Compile( Encoding.UTF8.GetBytes( Source ), new() { Utf8 = true } ).Pattern!;
		var words = PcreWordSequenceCompiler.CompileSequence( Source.AsMemory(), new() { Utf16 = true } ).Pattern!;
		foreach ( var mode in new[] { PcrePartialMode.Soft, PcrePartialMode.Hard } ) {
			var invalid = bytes.MatchPartial( new byte[] { 97, 255 }, mode );
			Assert.Equal( PcreByteDiagnosticCode.InvalidUtf8Subject, invalid.Diagnostic?.Code );
			Assert.Equal( 1, invalid.Diagnostic?.ByteOffset );
			Assert.Null( invalid.PartialRange );
			Assert.Null( invalid.Match );
			Assert.Equal( PcreByteDiagnosticCode.InvalidStartOffset, bytes.MatchPartial( "é"u8.ToArray(), mode, startOffset: 1 ).Diagnostic?.Code );
			var malformed = words.MatchPartial( "a\udfff".AsMemory(), mode );
			Assert.Equal( new PcreWordDiagnostic( PcreWordDiagnosticCode.InvalidUtf16Subject, 1 ), malformed.Diagnostic );
			Assert.Null( malformed.PartialRange );
			Assert.Null( malformed.Match );
			Assert.Equal( PcreWordDiagnosticCode.InvalidStartOffset, words.MatchPartial( "😀".AsMemory(), mode, startOffset: 1 ).Diagnostic?.Code );
			Assert.Equal( new PcreByteCapture( 0, 3 ), bytes.MatchPartial( "abX"u8.ToArray(), mode ).Match!.Captures[0] );
			Assert.Equal( new PcreWordCapture( 0, 3 ), words.MatchPartial( "abX".AsMemory(), mode ).Match!.Captures[0] );
		}
	}
}
