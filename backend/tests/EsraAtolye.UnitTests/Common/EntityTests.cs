using EsraAtolye.Domain.Common;

namespace EsraAtolye.UnitTests.Common;

public sealed class EntityTests
{
    private sealed class FirstEntity : Entity<Guid>
    {
        public FirstEntity()
        {
        }

        public FirstEntity(Guid id) : base(id)
        {
        }
    }

    private sealed class SecondEntity : Entity<Guid>
    {
        public SecondEntity(Guid id) : base(id)
        {
        }
    }

    private sealed class IntEntity : Entity<int>
    {
        public IntEntity()
        {
        }

        public IntEntity(int id) : base(id)
        {
        }
    }

    [Fact]
    public void Entities_with_same_id_are_equal()
    {
        var id = Guid.NewGuid();
        var left = new FirstEntity(id);
        var right = new FirstEntity(id);

        Assert.True(left.Equals(right));
        Assert.True(left.Equals((object)right));
        Assert.True(left == right);
        Assert.False(left != right);
        Assert.Equal(left.GetHashCode(), right.GetHashCode());
    }

    [Fact]
    public void Entities_with_different_ids_are_not_equal()
    {
        var left = new FirstEntity(Guid.NewGuid());
        var right = new FirstEntity(Guid.NewGuid());

        Assert.False(left.Equals(right));
        Assert.False(left == right);
        Assert.True(left != right);
    }

    [Fact]
    public void Entities_of_different_types_with_same_id_are_not_equal()
    {
        var id = Guid.NewGuid();
        Entity<Guid> left = new FirstEntity(id);
        Entity<Guid> right = new SecondEntity(id);

        Assert.False(left.Equals(right));
        Assert.False(left == right);
        Assert.True(left != right);
    }

    [Fact]
    public void Distinct_entities_with_default_guid_id_are_not_equal()
    {
        var left = new FirstEntity();
        var right = new FirstEntity(Guid.Empty);

        Assert.False(left.Equals(right));
        Assert.False(left == right);
        Assert.True(left != right);
    }

    [Fact]
    public void Distinct_entities_with_default_int_id_are_not_equal()
    {
        var left = new IntEntity();
        var right = new IntEntity(0);

        Assert.False(left.Equals(right));
        Assert.False(left == right);
        Assert.True(left != right);
    }

    [Fact]
    public void Same_instance_with_default_id_is_equal_to_itself()
    {
        var entity = new FirstEntity();
        var sameReference = entity;

        Assert.True(entity.Equals(sameReference));
        Assert.True(entity == sameReference);
        Assert.False(entity != sameReference);
    }

    [Fact]
    public void Entity_is_not_equal_to_null_and_two_nulls_are_equal()
    {
        var entity = new FirstEntity(Guid.NewGuid());
        FirstEntity? nullLeft = null;
        FirstEntity? nullRight = null;

        Assert.False(entity.Equals(null));
        Assert.False(entity == null);
        Assert.True(entity != null);
        Assert.True(nullLeft == nullRight);
        Assert.False(nullLeft != nullRight);
    }
}
