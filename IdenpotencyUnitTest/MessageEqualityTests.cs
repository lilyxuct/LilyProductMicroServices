using System;
using Product.Contracts.Events;
using Xunit;

namespace IdenpotencyUnitTest
{
    public class MessageEqualityTests
    {
        [Fact]
        public void ProductUpdated_SameValues_AreEqual()
        {
            var id = Guid.NewGuid();

            var left = new ProductUpdated(id, "Name", "Desc", 10.5m);
            var right = new ProductUpdated(id, "Name", "Desc", 10.5m);

            Assert.True(left == right);
            Assert.True(left.Equals(right));
        }

        [Fact]
        public void ProductUpdated_DifferentValues_AreNotEqual()
        {
            var id = Guid.NewGuid();

            var left = new ProductUpdated(id, "Name", "Desc", 10.5m);
            var right = new ProductUpdated(id, "Name-2", "Desc", 10.5m);

            Assert.False(left == right);
            Assert.False(left.Equals(right));
        }

        [Fact]
        public void ProductCreated_SameValues_AreEqual()
        {
            var id = Guid.NewGuid();

            var left = new ProductCreated(id, "Name", "Desc", 10.5m);
            var right = new ProductCreated(id, "Name", "Desc", 10.5m);

            Assert.True(left == right);
        }

        [Fact]
        public void ProductDeleted_SameValues_AreEqual()
        {
            var id = Guid.NewGuid();

            var left = new ProductDeleted(id);
            var right = new ProductDeleted(id);

            Assert.True(left == right);
        }
    }
}