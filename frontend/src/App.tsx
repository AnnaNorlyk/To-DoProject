import { useEffect, useState } from 'react';
import { api } from './api';
import ListCard from './components/ListCard';
import type { Todo, TodoList } from './types';
import './styles/app.css';

const getNextListName = (lists: TodoList[]) => {
    const usedNumbers = new Set(
        lists
            .map((list) => /^List (\d+)$/.exec(list.name)?.[1])
            .filter((number): number is string => number !== undefined)
            .map(Number)
    );

    let nextNumber = 1;
    while (usedNumbers.has(nextNumber)) {
        nextNumber += 1;
    }

    return `List ${nextNumber}`;
};

export default function App() {
    const [lists, setLists] = useState<TodoList[]>([]);
    const [loading, setLoading] = useState(true);
    const [adding, setAdding] = useState(false);

    /* fetch all lists (and their todos) on first mount */
    useEffect(() => {
        api
            .getLists()
            .then(setLists)
            .finally(() => setLoading(false));
    }, []);

    /* create a brand-new list on the server */
    const addList = async () => {
        setAdding(true);
        try {
            const newList = await api.addList(getNextListName(lists));
            setLists([...lists, { ...newList, todos: [] }]);
        } finally {
            setAdding(false);
        }
    };

    if (loading) return <p className="status">Loading…</p>;

    return (
        <div className="app-container">
            <button className="add-list-btn" onClick={addList} disabled={adding}>
                + Add List
            </button>

            <div className="lists-container">
                {lists.map((l) => (
                    <ListCard
                        key={l.id}
                        list={l}
                        onDeleted={() =>
                            setLists((curr) => curr.filter((x) => x.id !== l.id))
                        }
                        onListUpdated={(list: TodoList) =>
                            setLists((curr) =>
                                curr.map((x) => (x.id === list.id ? list : x))
                            )
                        }
                        onTodoAdded={(todo: Todo) =>
                            setLists((curr) =>
                                curr.map((x) =>
                                    x.id === l.id ? { ...x, todos: [...x.todos, todo] } : x
                                )
                            )
                        }
                        onTodoUpdated={(todo: Todo) =>
                            setLists((curr) =>
                                curr.map((x) =>
                                    x.id === l.id
                                        ? {
                                            ...x,
                                            todos: x.todos.map((t) => (t.id === todo.id ? todo : t)),
                                        }
                                        : x
                                )
                            )
                        }
                        onTodoDeleted={(todoId: number) =>
                            setLists((curr) =>
                                curr.map((x) =>
                                    x.id === l.id
                                        ? { ...x, todos: x.todos.filter((t) => t.id !== todoId) }
                                        : x
                                )
                            )
                        }
                    />
                ))}
            </div>
        </div>
    );
}
