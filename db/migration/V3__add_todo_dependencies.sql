ALTER TABLE todos
    ADD COLUMN depends_on_todo_id INT NULL,
    ADD CONSTRAINT fk_todos_dependency
        FOREIGN KEY (depends_on_todo_id)
        REFERENCES todos(id)
        ON DELETE SET NULL;
