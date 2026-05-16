import { useState } from 'react';
import { api } from '../api';
import TodoItem from './ToDoItem';
import type { ListCardProps } from './ListCardProps';

export default function ListCard({
    list,
    onDeleted,
    onTodoAdded,
    onTodoUpdated,
    onTodoDeleted,
}: ListCardProps) {
    const [input, setInput] = useState('');

    const handleAddTodo = async () => {
        if (!input.trim()) return;
        const todo = await api.addTodo(list.id, input.trim());
        onTodoAdded(todo);
        setInput('');
    };

    return (
        <div className="list-card">
            <div className="list-header">
                <h2>{list.name}</h2>

                <button
                    className="delete-list-btn"
                    onClick={async () => {
                        const success = await api.deleteList(list.id);
                        if (success) {
                            onDeleted();
                        } else {
                            alert("List deletion is currently disabled.");
                        }
                    }}
                    title="Delete list"
                >
                    ×
                </button>

            </div>

            <div className="input-group">
                <input
                    value={input}
                    onChange={(e) => setInput(e.target.value)}
                    type="text"
                    placeholder="New item…"
                    onKeyDown={(e) => e.key === 'Enter' && handleAddTodo()}
                />
                <button className="add-todo-btn" onClick={handleAddTodo}>
                    ＋
                </button>
            </div>

            <ul className="todo-list">
                {list.todos.map((t) => (
                    <TodoItem
                        key={t.id}
                        todo={t}
                        todos={list.todos}
                        onComplete={async () => {
                            try {
                                const updated = await api.completeTodo(t.id);
                                onTodoUpdated(updated);
                            } catch (error) {
                                alert(error instanceof Error ? error.message : 'Could not complete todo.');
                            }
                        }}
                        onDependencyChanged={async (dependsOnTodoId) => {
                            try {
                                const updated = await api.setDependency(t.id, dependsOnTodoId);
                                onTodoUpdated(updated);
                            } catch (error) {
                                alert(error instanceof Error ? error.message : 'Could not update dependency.');
                            }
                        }}
                        onDelete={async () => {
                            await api.deleteTodo(t.id);
                            onTodoDeleted(t.id);
                        }}
                    />
                ))}
            </ul>
        </div>
    );
}
