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
            var todo = new Todo();

            Assert.Equal(TodoPriority.Medium, todo.Priority);
        }

        [Fact]
        public void ApplyAutomaticPriority_OverdueIncompleteTodo_BecomesCritical()
        {
            var now = DateTime.UtcNow;
            var todo = new Todo
            {
                DueDate = now.AddMinutes(-1),
                Priority = TodoPriority.Low,
                IsCompleted = false
            };

            var changed = todo.ApplyAutomaticPriority(now);

            Assert.True(changed);
            Assert.Equal(TodoPriority.Critical, todo.Priority);
        }

        [Fact]
        public void ApplyAutomaticPriority_FutureDueDate_KeepsPriority()
        {
            var now = DateTime.UtcNow;
            var todo = new Todo
            {
                DueDate = now.AddMinutes(1),
                Priority = TodoPriority.High,
                IsCompleted = false
            };

            var changed = todo.ApplyAutomaticPriority(now);

            Assert.False(changed);
            Assert.Equal(TodoPriority.High, todo.Priority);
        }

        [Fact]
        public void ApplyAutomaticPriority_NoDueDate_KeepsPriority()
        {
            var todo = new Todo
            {
                DueDate = null,
                Priority = TodoPriority.Low,
                IsCompleted = false
            };

            var changed = todo.ApplyAutomaticPriority(DateTime.UtcNow);

            Assert.False(changed);
            Assert.Equal(TodoPriority.Low, todo.Priority);
        }

        [Fact]
        public void ApplyAutomaticPriority_CompletedOverdueTodo_KeepsPriority()
        {
            var now = DateTime.UtcNow;
            var todo = new Todo
            {
                DueDate = now.AddMinutes(-1),
                Priority = TodoPriority.High,
                IsCompleted = true
            };

            var changed = todo.ApplyAutomaticPriority(now);

            Assert.False(changed);
            Assert.Equal(TodoPriority.High, todo.Priority);
        }

        [Fact]
        public void ApplyAutomaticPriority_DueExactlyNow_KeepsPriority()
        {
            var now = DateTime.UtcNow;
            var todo = new Todo
            {
                DueDate = now,
                Priority = TodoPriority.Medium,
                IsCompleted = false
            };

            var changed = todo.ApplyAutomaticPriority(now);

            Assert.False(changed);
            Assert.Equal(TodoPriority.Medium, todo.Priority);
        }

        [Fact]
        public void ApplyAutomaticPriority_AlreadyCriticalOverdueTodo_IsUnchanged()
        {
            var now = DateTime.UtcNow;
            var todo = new Todo
            {
                DueDate = now.AddMinutes(-1),
                Priority = TodoPriority.Critical,
                IsCompleted = false
            };

            var changed = todo.ApplyAutomaticPriority(now);

            Assert.False(changed);
            Assert.Equal(TodoPriority.Critical, todo.Priority);
        }
    }
}
