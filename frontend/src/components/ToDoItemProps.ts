import type { Todo } from '../types';

export interface TodoItemProps {
    todo: Todo;
    todos: Todo[];
    onComplete: () => Promise<void>;
    onDependencyChanged: (dependsOnTodoId: number | null) => Promise<void>;
    onDelete: () => void;
}
