-- Migration 002: Link standard templates to task types, link tasks to templates, and add indexes

ALTER TABLE StandardTemplates ADD COLUMN TaskTypeId INTEGER REFERENCES TaskTypes(Id);
ALTER TABLE Tasks ADD COLUMN TemplateId INTEGER REFERENCES StandardTemplates(Id);
ALTER TABLE Tasks ADD COLUMN Title TEXT;

CREATE INDEX IF NOT EXISTS IX_StandardTemplates_TaskTypeId ON StandardTemplates(TaskTypeId);
CREATE INDEX IF NOT EXISTS IX_StandardSubTasks_TemplateId ON StandardSubTasks(TemplateId);
CREATE INDEX IF NOT EXISTS IX_Tasks_TemplateId ON Tasks(TemplateId);
CREATE INDEX IF NOT EXISTS IX_SubTaskInstances_TaskId ON SubTaskInstances(TaskId);
