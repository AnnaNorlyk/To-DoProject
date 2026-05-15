using System;
using API.Models;
using Xunit;

namespace API.Tests
{
    public sealed class TodoPriorityTests
    {
        [Fact]
        public void NewTodo_DefaultPriority_IsMedium()
        {
            // Arrange
            var todo = new Todo();

            // Act & Assert
            Assert.Equal(TodoPriority.Medium, todo.Priority);
        }

        [Fact]
        public void ApplyAutomaticPriority_OverdueIncompleteTodo_BecomesCritical()
        {
            // Arrange
            var now = DateTime.UtcNow;
            var todo = new Todo
            {
                DueDate = now.AddMinutes(-1),
                Priority = TodoPriority.Low,
                IsCompleted = false
            };

            // Act
            var changed = todo.ApplyAutomaticPriority(now);

            // Assert
            Assert.True(changed);
            Assert.Equal(TodoPriority.Critical, todo.Priority);
        }

        [Fact]
        public void ApplyAutomaticPriority_FutureDueDate_KeepsPriority()
        {
            // Arrange
            var now = DateTime.UtcNow;
            var todo = new Todo
            {
                DueDate = now.AddMinutes(1),
                Priority = TodoPriority.High,
                IsCompleted = false
            };

            // Act
            var changed = todo.ApplyAutomaticPriority(now);

            // Assert
            Assert.False(changed);
            Assert.Equal(TodoPriority.High, todo.Priority);
        }

        [Fact]
        public void ApplyAutomaticPriority_NoDueDate_KeepsPriority()
        {
            // Arrange
            var todo = new Todo
            {
                DueDate = null,
                Priority = TodoPriority.Low,
                IsCompleted = false
            };

            // Act
            var changed = todo.ApplyAutomaticPriority(DateTime.UtcNow);

            // Assert
            Assert.False(changed);
            Assert.Equal(TodoPriority.Low, todo.Priority);
        }

        [Fact]
        public void ApplyAutomaticPriority_CompletedOverdueTodo_KeepsPriority()
        {
            // Arrange
            var now = DateTime.UtcNow;
            var todo = new Todo
            {
                DueDate = now.AddMinutes(-1),
                Priority = TodoPriority.High,
                IsCompleted = true
            };

            // Act
            var changed = todo.ApplyAutomaticPriority(now);

            // Assert
            Assert.False(changed);
            Assert.Equal(TodoPriority.High, todo.Priority);
        }

        [Fact]
        public void ApplyAutomaticPriority_DueExactlyNow_KeepsPriority()
        {
            // Arrange
            var now = DateTime.UtcNow;
            var todo = new Todo
            {
                DueDate = now,
                Priority = TodoPriority.Medium,
                IsCompleted = false
            };

            // Act
            var changed = todo.ApplyAutomaticPriority(now);

            // Assert
            Assert.False(changed);
            Assert.Equal(TodoPriority.Medium, todo.Priority);
        }

        [Fact]
        public void ApplyAutomaticPriority_AlreadyCriticalOverdueTodo_IsUnchanged()
        {
            // Arrange
            var now = DateTime.UtcNow;
            var todo = new Todo
            {
                DueDate = now.AddMinutes(-1),
                Priority = TodoPriority.Critical,
                IsCompleted = false
            };

            // Act
            var changed = todo.ApplyAutomaticPriority(now);

            // Assert
            Assert.False(changed);
            Assert.Equal(TodoPriority.Critical, todo.Priority);
        }
    }
}
