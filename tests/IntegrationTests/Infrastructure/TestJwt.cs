using System.Security.Cryptography;

namespace IntegrationTests.Infrastructure;

public static class TestJwt
{
    public static string PublicKeyPem { get; }

    static TestJwt()
    {
        using var rsa = RSA.Create(2048);
        PublicKeyPem = rsa.ExportSubjectPublicKeyInfoPem();
    }
}
