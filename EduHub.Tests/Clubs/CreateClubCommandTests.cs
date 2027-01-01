using System.ComponentModel.DataAnnotations;
using EduHub.Application.Clubs;
using EduHub.Domain.Entities;
using EduHub.Domain.Interfaces;
using FluentAssertions;
using Moq;

namespace EduHub.Tests.Clubs;

public class CreateClubCommandTests
{
    [Fact]
    public async Task CreateClub_WithValidName_SavesAndReturnsClub()
    {
        var mockRepo = new Mock<IClubRepository>();
        var handler = new CreateClubCommandHandler(mockRepo.Object);

        var result = await handler.HandleAsync(new CreateClubCommand("CLB Tin học", "Cộng đồng lập trình"));

        result.Name.Should().Be("CLB Tin học");
        result.Description.Should().Be("Cộng đồng lập trình");
        mockRepo.Verify(r => r.AddAsync(It.Is<Club>(c => c.Name == "CLB Tin học"), default), Times.Once);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateClub_WhenNameEmpty_ThrowsValidationException(string invalidName)
    {
        var mockRepo = new Mock<IClubRepository>();
        var handler = new CreateClubCommandHandler(mockRepo.Object);

        var act = () => handler.HandleAsync(new CreateClubCommand(invalidName, null));

        await act.Should().ThrowAsync<ValidationException>();
        mockRepo.Verify(r => r.AddAsync(It.IsAny<Club>(), default), Times.Never);
    }
}
