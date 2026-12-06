
using Sims.Academics;
using Xunit;

namespace Sims.Tests;

public sealed class TermTests
{
    [Fact]
    public void TermStatusReturnsSemesterBreak()
    {
        // Arrange
        var term = new Term(
            "SP27",
            "Spring",
            new DateOnly(2027, 1, 1),
            new DateOnly(2027, 4, 30),
            2027,
            SemesterSeason.Spring,
            new DateOnly(2027, 4, 23));

        // Act
        var result = term.Status(
            new DateOnly(2027, 4, 24));

        // Assert
        Assert.Equal("Semester Break", result);
    }
}
