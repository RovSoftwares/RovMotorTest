using RovMotorTest.Core;
using RovMotorTest.Core.Modeller;

namespace RovMotorTest.Tests;

public sealed class OtomatikTestProfiliTestleri
{
    private static OtomatikTestProfili Profil()
    {
        return new OtomatikTestProfili(
        [
            new TestAdimi { HedefYuzde = 10, SureMs = 500 },
            new TestAdimi { HedefYuzde = 20, SureMs = 500 },
            new TestAdimi { HedefYuzde = 0, SureMs = 500 }
        ]);
    }

    [Fact]
    public void Profil_Adimlari_SiraylaIlerler()
    {
        var profil = Profil();

        Assert.Equal(10, profil.HedefYuzde);
        Assert.Equal(0, profil.AktifAdimIndex);
        Assert.Equal("Adım 1/3: %10", profil.AdimEtiketi);

        profil.Ilerle(600);

        Assert.Equal(20, profil.HedefYuzde);
        Assert.Equal(1, profil.AktifAdimIndex);
        Assert.Equal("Adım 2/3: %20", profil.AdimEtiketi);
        Assert.True(profil.Ilerleme > 0.3 && profil.Ilerleme < 0.6);
    }

    [Fact]
    public void Profil_Sonunda_TamamlanirVeHedefSifirlanir()
    {
        var profil = Profil();

        profil.Ilerle(1500);

        Assert.True(profil.Tamamlandi);
        Assert.Equal(0, profil.HedefYuzde);
        Assert.Equal(1.0, profil.Ilerleme, 3);
        Assert.Equal("Tamamlandı", profil.AdimEtiketi);
        Assert.Equal(0, profil.HedefYuzde);
    }

    [Fact]
    public void BosProfil_HataFirlatir()
    {
        Assert.Throws<ArgumentException>(() => new OtomatikTestProfili([]));
    }
}
