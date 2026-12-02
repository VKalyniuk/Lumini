namespace Kmg.Lumini.BuildingBlocks.Domain.UnitTests.Entities;

public class EntityTests
{
    [Fact]
    public void Equals_WhenSameTypeAndSameId_ReturnsTrue()
    {
        var id = Guid.NewGuid();
        var left = new TestEntity(id);
        var right = new TestEntity(id);

        left.Equals(right).ShouldBeTrue();
        (left == right).ShouldBeTrue();
        (left != right).ShouldBeFalse();
    }

    [Fact]
    public void Equals_WhenSameTypeButDifferentId_ReturnsFalse()
    {
        var left = new TestEntity(Guid.NewGuid());
        var right = new TestEntity(Guid.NewGuid());

        left.Equals(right).ShouldBeFalse();
        (left == right).ShouldBeFalse();
        (left != right).ShouldBeTrue();
    }

    [Fact]
    public void Equals_WhenDifferentTypesShareTheSameId_ReturnsFalse()
    {
        var id = Guid.NewGuid();
        var entity = new TestEntity(id);
        var other = new OtherEntity(id);

        entity.Equals(other).ShouldBeFalse();
    }

    [Fact]
    public void Equals_WhenComparedToNull_ReturnsFalse()
    {
        var entity = new TestEntity(Guid.NewGuid());

        entity.Equals(null).ShouldBeFalse();
        entity.Equals((object?)null).ShouldBeFalse();
    }

    [Fact]
    public void Equals_WhenSameReference_ReturnsTrue()
    {
        var entity = new TestEntity(Guid.NewGuid());

        entity.Equals(entity).ShouldBeTrue();
    }

    [Fact]
    public void EqualityOperators_WhenBothNull_TreatNullsAsEqual()
    {
        TestEntity? left = null;
        TestEntity? right = null;

        (left == right).ShouldBeTrue();
        (left != right).ShouldBeFalse();
    }

    [Fact]
    public void EqualityOperators_WhenOnlyOneSideIsNull_ReturnsNotEqual()
    {
        var entity = new TestEntity(Guid.NewGuid());

        (entity == null).ShouldBeFalse();
        (null == entity).ShouldBeFalse();
        (entity != null).ShouldBeTrue();
    }

    [Fact]
    public void GetHashCode_ForEqualEntities_IsEqual()
    {
        var id = Guid.NewGuid();

        new TestEntity(id).GetHashCode().ShouldBe(new TestEntity(id).GetHashCode());
    }

    [Fact]
    public void GetHashCode_ForDifferentTypesWithSameId_Differs()
    {
        var id = Guid.NewGuid();

        new TestEntity(id).GetHashCode().ShouldNotBe(new OtherEntity(id).GetHashCode());
    }
}
