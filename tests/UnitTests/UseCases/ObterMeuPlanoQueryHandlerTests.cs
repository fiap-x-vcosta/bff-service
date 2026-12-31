using Application.Abstractions.Clients;
using Application.Models;
using Application.UseCases.MeuPlano;
using Domain.Exceptions;
using Moq;

namespace UnitTests.UseCases;

public sealed class ObterMeuPlanoQueryHandlerTests
{
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Mock<IAssinaturaGateway> _assinatura = new();
    private readonly Mock<IUsoUploadGateway> _uso = new();

    public ObterMeuPlanoQueryHandlerTests()
    {
        _assinatura.Setup(a => a.ObterLimitesAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LimitesPlanoDto("padrao", 1024, 20480));
        _assinatura.Setup(a => a.ListarHistoricoAsync(_userId, 12, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                new PlanoDoMesDto("2026-02", "padrao", 20480),
                new PlanoDoMesDto("2026-01", "minimo", 2048)
            ]);
        _uso.Setup(u => u.ListarUsoMensalAsync(_userId, 12, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new UsoDoMesDto("2026-02", 42), new UsoDoMesDto("2025-12", 7)]);
    }

    [Fact]
    public async Task Handle_JuntaPlanoEUsoPorMes()
    {
        // Arrange
        var handler = CriarHandler();

        // Act
        var result = await handler.Handle(new ObterMeuPlanoQuery(_userId), CancellationToken.None);

        // Assert
        Assert.Equal("padrao", result.Plano);
        Assert.Equal(1024, result.MaxVideoMb);
        Assert.Equal(20480, result.MaxUploadMbMes);
        Assert.Equal(2, result.Meses.Count);
        var corrente = result.Meses[0];
        Assert.Equal("2026-02", corrente.Mes);
        Assert.Equal("padrao", corrente.Plano);
        Assert.Equal(20480, corrente.MaxUploadMbMes);
        Assert.Equal(42, corrente.BytesEnviados);
        var anterior = result.Meses[1];
        Assert.Equal("2026-01", anterior.Mes);
        Assert.Equal("minimo", anterior.Plano);
        Assert.Equal(2048, anterior.MaxUploadMbMes);
        Assert.Equal(0, anterior.BytesEnviados);
    }

    [Fact]
    public async Task Handle_UsoIndisponivel_Propaga()
    {
        // Arrange
        _uso.Setup(u => u.ListarUsoMensalAsync(_userId, 12, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new DownstreamUnavailableException("fora"));

        // Act / Assert
        await Assert.ThrowsAsync<DownstreamUnavailableException>(() =>
            CriarHandler().Handle(new ObterMeuPlanoQuery(_userId), CancellationToken.None));
    }

    private ObterMeuPlanoQueryHandler CriarHandler() => new(_assinatura.Object, _uso.Object);
}
