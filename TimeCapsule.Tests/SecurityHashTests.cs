using TimeCapsule.Services.Security;

namespace TimeCapsule.Tests;

public sealed class SecurityHashTests
{
    [Fact]
    public void Sha256_Returns64HexCharacters()
    {
        var hash = SecurityHash.Sha256("recovery-token");

        Assert.Equal(64, hash.Length);
        Assert.All(hash, character =>
            Assert.True(char.IsDigit(character) ||
                        (character >= 'a' && character <= 'f')));
    }

    [Fact]
    public void NormalizePhone_AddsPlusAndRemovesFormatting()
    {
        var phone = SecurityHash.NormalizePhone("+591 7001-2345");

        Assert.Equal("+59170012345", phone);
    }

    [Fact]
    public void MaskPhone_DoesNotExposeFullNumber()
    {
        var masked = SecurityHash.MaskPhone("+59170012345");

        Assert.DoesNotContain("70012345", masked);
        Assert.StartsWith("+***", masked);
    }

    [Fact]
    public void Sha256NormalizedIdentifier_NormalizesEmail()
    {
        var first = SecurityHash.Sha256NormalizedIdentifier(" Usuario@Example.COM ");
        var second = SecurityHash.Sha256NormalizedIdentifier("usuario@example.com");

        Assert.Equal(first, second);
    }
}
