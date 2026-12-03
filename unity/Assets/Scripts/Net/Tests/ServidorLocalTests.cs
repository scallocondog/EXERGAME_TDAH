// RF-01: la IP fija del QR que se puede poner en ip.txt
using NUnit.Framework;

namespace MoviMente.Net.Tests
{
    public sealed class ServidorLocalTests
    {
        [TestCase("192.168.137.1", "192.168.137.1")]
        [TestCase("  10.0.0.5 \r\n", "10.0.0.5")]
        [TestCase("192.168.1.10\nnota del profe", "192.168.1.10")]
        public void IpFija_TomaLaPrimeraLineaSiEsUnaIPv4(string texto, string esperada)
        {
            Assert.That(ServidorLocal.IpFija(texto), Is.EqualTo(esperada));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("mi-pc.local")]
        [TestCase("::1")]
        [TestCase("999.1.1.1")]
        public void IpFija_SinUnaIPv4Valida_EsNull(string texto)
        {
            Assert.That(ServidorLocal.IpFija(texto), Is.Null);
        }
    }
}
