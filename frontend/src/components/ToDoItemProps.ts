import type { Todo } from '../types';

export interface TodoItemProps {
    todo: Todo;
    onComplete: () => Promise<void>;
    onPriorityChanged: (priority: string) => Promise<void>;
    onDelete: () => void;
}
