// types.ts
export interface Todo {
    id: number;
    text: string;
    created: string;
    dueDate?: string | null;
    isCompleted: boolean;
    priority: string;
    dependsOnTodoId?: number | null;
}

export interface TodoList {
    id: number;
    name: string;
    created: string;
    todos: Todo[];
}
