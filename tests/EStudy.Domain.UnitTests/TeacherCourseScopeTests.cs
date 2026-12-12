using EStudy.Domain.Common;
using EStudy.Domain.Content;
using Xunit;

namespace EStudy.Domain.UnitTests;

public sealed class TeacherCourseScopeTests
{
    [Fact]
    public void Independent_capabilities_and_revision_preserve_assignment_identity()
    {
        var teacher = Guid.NewGuid();
        var course = Guid.NewGuid();
        var version = Guid.NewGuid();
        var admin = Guid.NewGuid();
        var first = Guid.NewGuid();
        var next = Guid.NewGuid();
        var at = DateTimeOffset.UtcNow;
        var scope = new TeacherCourseScope(teacher, course, version, admin, first, false, true, false, at);
        Assert.False(scope.Authoring);
        Assert.True(scope.Guidance);
        Assert.False(scope.Analytics);
        Assert.Throws<DomainException>(() => scope.Change(Guid.NewGuid(), next, admin, true, false, true, at));
        Assert.Equal(first, scope.Revision);
        Assert.True(scope.Guidance);
        scope.Change(first, next, admin, true, false, true, at.AddSeconds(1));
        Assert.Equal(teacher, scope.TeacherId);
        Assert.Equal(course, scope.CourseId);
        Assert.Equal(version, scope.AnchorVersionId);
        Assert.True(scope.Authoring);
        Assert.False(scope.Guidance);
        Assert.True(scope.Analytics);
        scope.Change(next, Guid.NewGuid(), admin, false, false, false, at.AddSeconds(2));
        Assert.False(scope.Authoring || scope.Guidance || scope.Analytics);
    }

    [Fact]
    public void Empty_scope_and_self_assignment_are_rejected()
    {
        var teacher = Guid.NewGuid();
        Assert.Throws<DomainException>(() => new TeacherCourseScope(teacher, Guid.NewGuid(), Guid.NewGuid(), teacher,
            Guid.NewGuid(), true, true, true, DateTimeOffset.UtcNow));
        Assert.Throws<DomainException>(() => new TeacherCourseScope(teacher, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            Guid.NewGuid(), false, false, false, DateTimeOffset.UtcNow));
    }
}
