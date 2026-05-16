using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using API.Data;
using API.Services;
using FeatureHubSDK;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;
using API.Models;

namespace API.Tests
{
    internal sealed class TestLogger<T> : ILogger<T>
    {
        private sealed class NullScope : IDisposable
        {
            public static readonly NullScope Instance = new();
            public void Dispose() { }
        }

        public readonly List<(LogLevel Level, string Msg)> Records = new();

        public IDisposable BeginScope<TState>(TState state) where TState : notnull => NullScope.Instance;
        public bool IsEnabled(LogLevel level) => true;

        public void Log<TState>(LogLevel level, EventId id, TState state,
                                Exception? exception,
                                Func<TState, Exception?, string> formatter)
            => Records.Add((level, formatter(state, exception)));
    }

    public sealed class TodoListServiceTests
    {
        private static (TodoListService svc, TestLogger<TodoListService> log) BuildService(bool flagEnabled = true)
        {
            var (svc, log, _) = BuildServiceWithContext(flagEnabled);
            return (svc, log);
        }

        private static (TodoListService svc, TestLogger<TodoListService> log, TodoContext ctx) BuildServiceWithContext(bool flagEnabled = true)
        {
            var opts = new DbContextOptionsBuilder<TodoContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            var ctx = new TodoContext(opts);

            var log = new TestLogger<TodoListService>();

            var ctxMock = new Mock<IClientContext>();
            ctxMock.Setup(c => c.IsSet("enableListDeletion")).Returns(true);
            var feature = new Mock<IFeature>();
            feature.SetupGet(f => f.IsEnabled).Returns(flagEnabled);
            ctxMock.Setup(c => c["enableListDeletion"]).Returns(feature.Object);

            return (new TodoListService(ctx, log, ctxMock.Object), log, ctx);
        }

        [Fact]
        public async Task AddList_SavesAndLogs()
        {
            var (svc, log) = BuildService();
            var dto = await svc.AddListAsync("New List");

            Assert.Equal("New List", dto.Name);
            Assert.Contains(log.Records, r => r.Msg.Contains("Added new list"));
        }

        [Fact]
        public async Task GetAllLists_Empty_Logs()
        {
            var (svc, log) = BuildService();
            var all = await svc.GetAllListsAsync();

            Assert.Empty(all);
            Assert.Contains(log.Records, r => r.Msg.Contains("Retrieving all lists"));
        }

        [Fact]
        public async Task AddTodo_SavesAndLogs()
        {
            var (svc, log) = BuildService();
            var list = await svc.AddListAsync("L");
            var todo = await svc.AddTodoAsync(list.Id, "task");

            Assert.Equal("task", todo.Text);
            Assert.Equal("Medium", todo.Priority);
            Assert.Contains(log.Records, r => r.Msg.Contains("Added todo"));
        }

        [Fact]
        public async Task GetTodos_OverdueIncompleteTodo_BecomesCritical()
        {
            var (svc, _, ctx) = BuildServiceWithContext();
            var list = await svc.AddListAsync("L");
            ctx.Todos.Add(new Todo
            {
                Text = "overdue",
                Created = DateTime.UtcNow,
                DueDate = DateTime.UtcNow.AddDays(-1),
                Priority = TodoPriority.Low,
                IsCompleted = false,
                TodoListId = list.Id
            });
            await ctx.SaveChangesAsync();

            var todos = await svc.GetTodosAsync(list.Id);

            Assert.Single(todos);
            Assert.Equal("Critical", todos[0].Priority);
        }

        [Fact]
        public async Task GetTodos_CompletedOverdueTodo_KeepsPriority()
        {
            var (svc, _, ctx) = BuildServiceWithContext();
            var list = await svc.AddListAsync("L");
            ctx.Todos.Add(new Todo
            {
                Text = "completed",
                Created = DateTime.UtcNow,
                DueDate = DateTime.UtcNow.AddDays(-1),
                Priority = TodoPriority.High,
                IsCompleted = true,
                TodoListId = list.Id
            });
            await ctx.SaveChangesAsync();

            var todos = await svc.GetTodosAsync(list.Id);

            Assert.Single(todos);
            Assert.Equal("High", todos[0].Priority);
        }

        [Fact]
        public async Task SetDependency_ValidDependency_SavesDependency()
        {
            var (svc, _) = BuildService();
            var list = await svc.AddListAsync("L");
            var dependency = await svc.AddTodoAsync(list.Id, "first");
            var dependent = await svc.AddTodoAsync(list.Id, "second");

            var result = await svc.SetDependencyAsync(dependent.Id, dependency.Id);

            Assert.True(result.Success);
            Assert.Equal(dependency.Id, result.Todo!.DependsOnTodoId);
        }

        [Fact]
        public async Task SetDependency_NullDependency_ClearsDependency()
        {
            var (svc, _) = BuildService();
            var list = await svc.AddListAsync("L");
            var dependency = await svc.AddTodoAsync(list.Id, "first");
            var dependent = await svc.AddTodoAsync(list.Id, "second");
            await svc.SetDependencyAsync(dependent.Id, dependency.Id);

            var result = await svc.SetDependencyAsync(dependent.Id, null);

            Assert.True(result.Success);
            Assert.Null(result.Todo!.DependsOnTodoId);
        }

        [Fact]
        public async Task SetDependency_SameTodo_ReturnsValidationError()
        {
            var (svc, _) = BuildService();
            var list = await svc.AddListAsync("L");
            var todo = await svc.AddTodoAsync(list.Id, "task");

            var result = await svc.SetDependencyAsync(todo.Id, todo.Id);

            Assert.False(result.Success);
            Assert.Contains("itself", result.Error);
        }

        [Fact]
        public async Task SetDependency_MissingDependency_ReturnsValidationError()
        {
            var (svc, _) = BuildService();
            var list = await svc.AddListAsync("L");
            var todo = await svc.AddTodoAsync(list.Id, "task");

            var result = await svc.SetDependencyAsync(todo.Id, 999);

            Assert.False(result.Success);
            Assert.Contains("not found", result.Error);
        }

        [Fact]
        public async Task SetDependency_DifferentList_ReturnsValidationError()
        {
            var (svc, _) = BuildService();
            var firstList = await svc.AddListAsync("A");
            var secondList = await svc.AddListAsync("B");
            var todo = await svc.AddTodoAsync(firstList.Id, "task");
            var otherListTodo = await svc.AddTodoAsync(secondList.Id, "other");

            var result = await svc.SetDependencyAsync(todo.Id, otherListTodo.Id);

            Assert.False(result.Success);
            Assert.Contains("same list", result.Error);
        }

        [Fact]
        public async Task SetDependency_CircularDependency_ReturnsValidationError()
        {
            var (svc, _) = BuildService();
            var list = await svc.AddListAsync("L");
            var first = await svc.AddTodoAsync(list.Id, "first");
            var second = await svc.AddTodoAsync(list.Id, "second");
            var third = await svc.AddTodoAsync(list.Id, "third");
            await svc.SetDependencyAsync(second.Id, first.Id);
            await svc.SetDependencyAsync(third.Id, second.Id);

            var result = await svc.SetDependencyAsync(first.Id, third.Id);

            Assert.False(result.Success);
            Assert.Contains("circular", result.Error);
        }

        [Fact]
        public async Task SetDependency_CompletedTodo_ReturnsValidationError()
        {
            var (svc, _) = BuildService();
            var list = await svc.AddListAsync("L");
            var dependency = await svc.AddTodoAsync(list.Id, "first");
            var completedTodo = await svc.AddTodoAsync(list.Id, "second");
            await svc.CompleteTodoAsync(completedTodo.Id);

            var result = await svc.SetDependencyAsync(completedTodo.Id, dependency.Id);

            Assert.False(result.Success);
            Assert.Contains("Completed", result.Error);
        }

        [Fact]
        public async Task CompleteTodo_IncompleteDependency_ReturnsValidationError()
        {
            var (svc, _) = BuildService();
            var list = await svc.AddListAsync("L");
            var dependency = await svc.AddTodoAsync(list.Id, "first");
            var dependent = await svc.AddTodoAsync(list.Id, "second");
            await svc.SetDependencyAsync(dependent.Id, dependency.Id);

            var result = await svc.CompleteTodoAsync(dependent.Id);

            Assert.False(result.Success);
            Assert.Contains("dependency is completed", result.Error);
        }

        [Fact]
        public async Task CompleteTodo_CompletedDependency_CompletesTodo()
        {
            var (svc, _) = BuildService();
            var list = await svc.AddListAsync("L");
            var dependency = await svc.AddTodoAsync(list.Id, "first");
            var dependent = await svc.AddTodoAsync(list.Id, "second");
            await svc.SetDependencyAsync(dependent.Id, dependency.Id);
            await svc.CompleteTodoAsync(dependency.Id);

            var result = await svc.CompleteTodoAsync(dependent.Id);

            Assert.True(result.Success);
            Assert.True(result.Todo!.IsCompleted);
        }

        [Fact]
        public async Task GetTodos_ReturnsOrdered_AndLogs()
        {
            var (svc, log) = BuildService();
            var list = await svc.AddListAsync("L");
            await svc.AddTodoAsync(list.Id, "a");
            await svc.AddTodoAsync(list.Id, "b");

            var todos = await svc.GetTodosAsync(list.Id);

            Assert.Equal(2, todos.Count);
            Assert.True(todos[0].Id < todos[1].Id);
            Assert.Contains(log.Records, r => r.Msg.Contains($"Fetching todos for list ID {list.Id}"));
        }

        [Fact]
        public async Task UpdateTodo_Existing_LogsInfo()
        {
            var (svc, log) = BuildService();
            var list = await svc.AddListAsync("L");
            var t = await svc.AddTodoAsync(list.Id, "old");

            var upd = await svc.UpdateTodoAsync(t.Id, "new");

            Assert.NotNull(upd);
            Assert.Equal("new", upd!.Text);
            Assert.Contains(log.Records, r => r.Msg.Contains("Updated todo"));
        }

        [Fact]
        public async Task UpdateTodo_NotFound_LogsWarning()
        {
            var (svc, log) = BuildService();
            var upd = await svc.UpdateTodoAsync(999, "x");

            Assert.Null(upd);
            Assert.Contains(log.Records, r => r.Level == LogLevel.Warning && r.Msg.Contains("not found"));
        }

        [Fact]
        public async Task DeleteTodo_Existing_LogsInfo()
        {
            var (svc, log) = BuildService();
            var list = await svc.AddListAsync("L");
            var t = await svc.AddTodoAsync(list.Id, "d");

            var ok = await svc.DeleteTodoAsync(t.Id);

            Assert.True(ok);
            Assert.Contains(log.Records, r => r.Msg.Contains("Deleted todo"));
        }

        [Fact]
        public async Task DeleteTodo_WithDependents_ReturnsFalse()
        {
            var (svc, log) = BuildService();
            var list = await svc.AddListAsync("L");
            var dependency = await svc.AddTodoAsync(list.Id, "first");
            var dependent = await svc.AddTodoAsync(list.Id, "second");
            await svc.SetDependencyAsync(dependent.Id, dependency.Id);

            var ok = await svc.DeleteTodoAsync(dependency.Id);

            Assert.False(ok);
            Assert.Contains(log.Records, r => r.Level == LogLevel.Warning && r.Msg.Contains("depend"));
        }

        [Fact]
        public async Task DeleteTodo_NotFound_LogsWarning()
        {
            var (svc, log) = BuildService();
            var ok = await svc.DeleteTodoAsync(999);

            Assert.False(ok);
            Assert.Contains(log.Records, r => r.Level == LogLevel.Warning && r.Msg.Contains("not found"));
        }

        [Fact]
        public async Task DeleteList_FlagDisabled_LogsWarning()
        {
            var (svc, log) = BuildService(flagEnabled: false);
            var list = await svc.AddListAsync("L");

            var ok = await svc.DeleteListAsync(list.Id);

            Assert.False(ok);
            Assert.Contains(log.Records, r => r.Level == LogLevel.Warning && r.Msg.Contains("feature is disabled"));
        }

        [Fact]
        public async Task DeleteList_NotFound_LogsWarning()
        {
            var (svc, log) = BuildService();
            var ok = await svc.DeleteListAsync(999);

            Assert.False(ok);
            Assert.Contains(log.Records, r => r.Level == LogLevel.Warning && r.Msg.Contains("No list was found"));
        }

        [Fact]
        public async Task DeleteList_HappyPath_LogsInfo()
        {
            var (svc, log) = BuildService();
            var list = await svc.AddListAsync("Z");

            var ok = await svc.DeleteListAsync(list.Id);

            Assert.True(ok);
            Assert.Contains(log.Records, r => r.Msg.Contains("Successfully deleted"));
        }
    }
}
