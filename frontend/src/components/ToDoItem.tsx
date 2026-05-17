import type { TodoItemProps } from './ToDoItemProps';

export default function TodoItem({
    todo,
    onComplete,
    onPriorityChanged,
    onDelete,
}: TodoItemProps) {
    return (
        <li className={`todo-item ${todo.isCompleted ? 'todo-item-completed' : ''}`}>
            <div className="todo-row">
                <span className="todo-text">{todo.text}</span>
                <select
                    className="priority-select"
                    value={todo.priority}
                    onChange={(e) => onPriorityChanged(e.target.value)}
                    disabled={todo.isCompleted}
                    title="Priority"
                >
                    <option value="Low">Low</option>
                    <option value="Medium">Medium</option>
                    <option value="High">High</option>
                    <option value="Critical">Critical</option>
                </select>
            </div>

            <div className="todo-row">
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
