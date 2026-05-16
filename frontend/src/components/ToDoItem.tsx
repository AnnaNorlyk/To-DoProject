import type { TodoItemProps } from './ToDoItemProps';

export default function TodoItem({
    todo,
    todos,
    onComplete,
    onDependencyChanged,
    onDelete,
}: TodoItemProps) {
    const availableDependencies = todos.filter((item) => item.id !== todo.id);

    return (
        <li className={`todo-item ${todo.isCompleted ? 'todo-item-completed' : ''}`}>
            <div className="todo-row">
                <span className="todo-text">{todo.text}</span>
                <span className="priority-badge">{todo.priority}</span>
            </div>

            <div className="todo-row">
                <select
                    className="dependency-select"
                    value={todo.dependsOnTodoId ?? ''}
                    onChange={(e) =>
                        onDependencyChanged(e.target.value ? Number(e.target.value) : null)
                    }
                    title="Depends on"
                >
                    <option value="">No dependency</option>
                    {availableDependencies.map((item) => (
                        <option key={item.id} value={item.id}>
                            {item.text}
                        </option>
                    ))}
                </select>

                <button
                    className="complete-todo-btn"
                    onClick={onComplete}
                    disabled={todo.isCompleted}
                    title="Complete todo"
                >
                    Done
                </button>

                <button className="delete-todo-btn" onClick={onDelete} title="Delete todo">
                    x
                </button>
            </div>
        </li>
    );
}
