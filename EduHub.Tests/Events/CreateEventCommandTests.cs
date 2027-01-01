using EduHub.Application.Events;
using EduHub.Domain.Entities;
using EduHub.Domain.Interfaces;
using FluentAssertions;
using Moq;

namespace EduHub.Tests.Events;

public class CreateEventCommandTests
{
    [Fact]
    public async Task CreateEvent_WithValidData_ReturnsEvent()
    {
        var club = Club.Create("CLB Tin học", "Mô tả");
        var mockEvents = new Mock<IEventRepository>();
        var mockClubs = new Mock<IClubRepository>();
        mockClubs.Setup(r => r.GetByIdAsync(club.Id, default)).ReturnsAsync(club);
        var handler = new CreateEventCommandHandler(mockEvents.Object, mockClubs.Object);
        var startTime = DateTime.UtcNow.AddDays(3);

        var result = await handler.HandleAsync(new CreateEventCommand(club.Id, "Workshop .NET", 50, startTime));

        result.Name.Should().Be("Workshop .NET");
        result.ClubId.Should().Be(club.Id);
        result.Capacity.Should().Be(50);
        mockEvents.Verify(r => r.AddAsync(It.Is<Event>(e => e.Name == "Workshop .NET"), default), Times.Once);
    }

    [Fact]
    public async Task CreateEvent_WithNegativeCapacity_ThrowsException()
    {
        var club = Club.Create("CLB Tin học", "Mô tả");
        var mockEvents = new Mock<IEventRepository>();
        var mockClubs = new Mock<IClubRepository>();
        mockClubs.Setup(r => r.GetByIdAsync(club.Id, default)).ReturnsAsync(club);
        var handler = new CreateEventCommandHandler(mockEvents.Object, mockClubs.Object);

        var act = () => handler.HandleAsync(new CreateEventCommand(club.Id, "Workshop .NET", -10, DateTime.UtcNow.AddDays(3)));

        await act.Should().ThrowAsync<ArgumentException>();
        mockEvents.Verify(r => r.AddAsync(It.IsAny<Event>(), default), Times.Never);
    }

    [Fact]
    public async Task CreateEvent_WhenClubNotFound_ThrowsKeyNotFound()
    {
        var mockEvents = new Mock<IEventRepository>();
        var mockClubs = new Mock<IClubRepository>();
        mockClubs.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), default)).ReturnsAsync((Club?)null);
        var handler = new CreateEventCommandHandler(mockEvents.Object, mockClubs.Object);

        var act = () => handler.HandleAsync(new CreateEventCommand(Guid.NewGuid(), "Workshop .NET", 50, DateTime.UtcNow.AddDays(3)));

        await act.Should().ThrowAsync<KeyNotFoundException>();
        mockEvents.Verify(r => r.AddAsync(It.IsAny<Event>(), default), Times.Never);
    }
}
