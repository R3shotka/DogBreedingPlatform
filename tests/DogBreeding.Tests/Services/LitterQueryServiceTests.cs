using DogBreeding.Application.DTOs;
using DogBreeding.Application.Interfaces.Repositories;
using DogBreeding.Application.Services;
using DogBreeding.Domain.Entities;
using DogBreeding.Domain.Enums;
using Moq;

namespace DogBreeding.Tests.Services;

public class LitterQueryServiceTests
{
    private readonly Mock<ILitterRepository> _litterRepository = new();

    private LitterQueryService CreateService() => new(_litterRepository.Object);

    [Fact]
    public async Task GetLittersAsync_MapsEntitiesToDtosCorrectly()
    {
        var breederId = Guid.NewGuid();
        var litter = new Litter(breederId, LitterStatus.Approved);
        _litterRepository
            .Setup(r => r.GetPagedAsync(
                breederId, It.IsAny<LitterStatus?>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Litter> { litter }, 1));

        var service = CreateService();
        var result = await service.GetLittersAsync(breederId, new LitterListQuery());

        var dto = Assert.Single(result.Items);
        Assert.Equal(litter.Id, dto.Id);
        Assert.Equal(litter.BreederId, dto.BreederId);
        Assert.Equal(litter.CreatedAt, dto.CreatedAt);
        Assert.Equal("Approved", dto.Status);
        Assert.Equal(1, result.TotalCount);
    }

    [Theory]
    [InlineData(-5, 0, 1, 10)]
    [InlineData(0, -1, 1, 10)]
    [InlineData(2, 500, 2, 100)]
    [InlineData(3, 20, 3, 20)]
    public async Task GetLittersAsync_InvalidPaginationParameters_ClampsToSafeValues(
        int requestedPage, int requestedSize, int expectedPage, int expectedSize)
    {
        var breederId = Guid.NewGuid();
        _litterRepository
            .Setup(r => r.GetPagedAsync(
                breederId, It.IsAny<LitterStatus?>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Litter>(), 0));

        var service = CreateService();
        var query = new LitterListQuery { PageNumber = requestedPage, PageSize = requestedSize };
        await service.GetLittersAsync(breederId, query);

        _litterRepository.Verify(
            r => r.GetPagedAsync(
                breederId, It.IsAny<LitterStatus?>(), expectedPage, expectedSize, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task GetLittersAsync_StatusFilterProvided_PassesFilterToRepository()
    {
        var breederId = Guid.NewGuid();
        _litterRepository
            .Setup(r => r.GetPagedAsync(
                breederId, It.IsAny<LitterStatus?>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Litter>(), 0));

        var service = CreateService();

        await service.GetLittersAsync(breederId, new LitterListQuery { Status = LitterStatus.Draft });
        _litterRepository.Verify(
            r => r.GetPagedAsync(
                breederId, LitterStatus.Draft, It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Once);

        await service.GetLittersAsync(breederId, new LitterListQuery { Status = null });
        _litterRepository.Verify(
            r => r.GetPagedAsync(
                breederId, null, It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
