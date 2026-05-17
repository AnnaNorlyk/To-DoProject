ALTER TABLE todolists
    ADD COLUMN due_date datetime NULL;

ALTER TABLE todos
    DROP FOREIGN KEY fk_todos_dependency;

ALTER TABLE todos
    DROP COLUMN depends_on_todo_id;
