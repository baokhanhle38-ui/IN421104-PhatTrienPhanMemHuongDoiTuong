using EduHub.Application.Registrations;
using EduHub.Domain.Entities;
using EduHub.Domain.Interfaces;
using FluentAssertions;
using Moq;

namespace EduHub.Tests.Registrations;

public class RegisterForEventTests
{
    [Fact]
    public async Task Register_WhenEventNotFull_CreatesRegistration()
    {
        var ev = Event.Create("Workshop .NET", Guid.NewGuid(), DateTime.UtcNow.AddDays(2), 50);
        var memberId = Guid.NewGuid();
        var mockEvents = new Mock<IEventRepository>();
        var mockRegs = new Mock<IRegistrationRepository>();
        mockEvents.Setup(r => r.GetByIdAsync(ev.Id, default)).ReturnsAsync(ev);
        mockRegs.Setup(r => r.ExistsAsync(ev.Id, memberId, default)).ReturnsAsync(false);
        mockRegs.Setup(r => r.CountByEventAsync(ev.Id, default)).ReturnsAsync(10);
        var handler = new RegisterForEventCommandHandler(mockEvents.Object, mockRegs.Object);

        var result = await handler.HandleAsync(new RegisterForEventCommand(ev.Id, memberId));

        result.EventId.Should().Be(ev.Id);
        result.MemberId.Should().Be(memberId);
        mockRegs.Verify(r => r.AddAsync(It.Is<Registration>(reg => reg.EventId == ev.Id && reg.MemberId == memberId), default), Times.Once);
    }

    [Fact]
    public async Task Register_WhenEventFull_ThrowsException()
    {
        var ev = Event.Create("Workshop .NET", Guid.NewGuid(), DateTime.UtcNow.AddDays(2), 2);
        var memberId = Guid.NewGuid();
        var mockEvents = new Mock<IEventRepository>();
        var mockRegs = new Mock<IRegistrationRepository>();
        mockEvents.Setup(r => r.GetByIdAsync(ev.Id, default)).ReturnsAsync(ev);
        mockRegs.Setup(r => r.ExistsAsync(ev.Id, memberId, default)).ReturnsAsync(false);
        mockRegs.Setup(r => r.CountByEventAsync(ev.Id, default)).ReturnsAsync(2);
        var handler = new RegisterForEventCommandHandler(mockEvents.Object, mockRegs.Object);

        var act = () => handler.HandleAsync(new RegisterForEventCommand(ev.Id, memberId));

        await act.Should().ThrowAsync<InvalidOperationException>();
        mockRegs.Verify(r => r.AddAsync(It.IsAny<Registration>(), default), Times.Never);
    }

    [Fact]
    public async Task Register_Duplicate_ThrowsException()
    {
        var ev = Event.Create("Workshop .NET", Guid.NewGuid(), DateTime.UtcNow.AddDays(2), 50);
        var memberId = Guid.NewGuid();
        var mockEvents = new Mock<IEventRepository>();
        var mockRegs = new Mock<IRegistrationRepository>();
        mockEvents.Setup(r => r.GetByIdAsync(ev.Id, default)).ReturnsAsync(ev);
        mockRegs.Setup(r => r.ExistsAsync(ev.Id, memberId, default)).ReturnsAsync(true);
        var handler = new RegisterForEventCommandHandler(mockEvents.Object, mockRegs.Object);

        var act = () => handler.HandleAsync(new RegisterForEventCommand(ev.Id, memberId));

        await act.Should().ThrowAsync<InvalidOperationException>();
        mockRegs.Verify(r => r.AddAsync(It.IsAny<Registration>(), default), Times.Never);
    }
}
