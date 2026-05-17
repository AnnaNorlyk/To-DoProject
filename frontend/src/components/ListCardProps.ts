import type { Todo, TodoList } from '../types';

export interface ListCardProps {
    list: TodoList;
    onDeleted: () => void;
    onListUpdated: (list: TodoList) => void;
    onTodoAdded: (todo: Todo) => void;
    onTodoUpdated: (todo: Todo) => void;
    onTodoDeleted: (todoId: number) => void;
}
