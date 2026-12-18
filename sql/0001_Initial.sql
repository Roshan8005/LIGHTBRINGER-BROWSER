-- LIGHTBRINGER BROWSER — Migration 0001_Initial.sql
PRAGMA journal_mode = WAL;
PRAGMA foreign_keys = ON;

CREATE TABLE profiles (
    id              TEXT PRIMARY KEY,
    name            TEXT NOT NULL,
    icon            TEXT NOT NULL DEFAULT 'globe',
    accent_color    TEXT NOT NULL DEFAULT '#0f2b4c',
    data_folder     TEXT NOT NULL UNIQUE,
    proxy_url       TEXT,
    is_default      INTEGER NOT NULL DEFAULT 0,
    created_utc     TEXT NOT NULL,
    updated_utc     TEXT NOT NULL
);

CREATE TABLE workspaces (
    id              TEXT PRIMARY KEY,
    profile_id      TEXT NOT NULL REFERENCES profiles(id) ON DELETE CASCADE,
    name            TEXT NOT NULL,
    sort_order      INTEGER NOT NULL DEFAULT 0,
    is_archived     INTEGER NOT NULL DEFAULT 0,
    created_utc     TEXT NOT NULL
);

CREATE TABLE tab_groups (
    id              TEXT PRIMARY KEY,
    workspace_id    TEXT NOT NULL REFERENCES workspaces(id) ON DELETE CASCADE,
    title           TEXT NOT NULL,
    color_hex       TEXT NOT NULL DEFAULT '#d97706',
    is_collapsed    INTEGER NOT NULL DEFAULT 0
);

CREATE TABLE sessions (
    id              TEXT PRIMARY KEY,
    profile_id      TEXT NOT NULL REFERENCES profiles(id) ON DELETE CASCADE,
    window_bounds   TEXT,
    saved_utc       TEXT NOT NULL,
    is_clean_exit   INTEGER NOT NULL DEFAULT 0
);

CREATE TABLE session_tabs (
    id              TEXT PRIMARY KEY,
    session_id      TEXT NOT NULL REFERENCES sessions(id) ON DELETE CASCADE,
    workspace_id    TEXT NOT NULL REFERENCES workspaces(id) ON DELETE CASCADE,
    tab_group_id    TEXT REFERENCES tab_groups(id) ON DELETE SET NULL,
    url             TEXT NOT NULL,
    title           TEXT NOT NULL DEFAULT '',
    sort_order      INTEGER NOT NULL,
    is_pinned       INTEGER NOT NULL DEFAULT 0,
    is_active       INTEGER NOT NULL DEFAULT 0
);

CREATE TABLE bookmark_folders (
    id              TEXT PRIMARY KEY,
    profile_id      TEXT NOT NULL REFERENCES profiles(id) ON DELETE CASCADE,
    parent_id       TEXT REFERENCES bookmark_folders(id) ON DELETE CASCADE,
    name            TEXT NOT NULL,
    sort_order      INTEGER NOT NULL DEFAULT 0
);

CREATE TABLE bookmarks (
    id              TEXT PRIMARY KEY,
    profile_id      TEXT NOT NULL REFERENCES profiles(id) ON DELETE CASCADE,
    folder_id       TEXT REFERENCES bookmark_folders(id) ON DELETE SET NULL,
    title           TEXT NOT NULL,
    url             TEXT NOT NULL,
    sort_order      INTEGER NOT NULL DEFAULT 0,
    created_utc     TEXT NOT NULL
);

CREATE TABLE history_entries (
    id              INTEGER PRIMARY KEY AUTOINCREMENT,
    profile_id      TEXT NOT NULL REFERENCES profiles(id) ON DELETE CASCADE,
    url             TEXT NOT NULL,
    title           TEXT NOT NULL DEFAULT '',
    visited_utc     TEXT NOT NULL,
    visit_count     INTEGER NOT NULL DEFAULT 1
);
CREATE INDEX idx_history_profile_time ON history_entries(profile_id, visited_utc DESC);

CREATE TABLE downloads (
    id              TEXT PRIMARY KEY,
    profile_id      TEXT NOT NULL REFERENCES profiles(id) ON DELETE CASCADE,
    url             TEXT NOT NULL,
    target_path     TEXT NOT NULL,
    total_bytes     INTEGER,
    received_bytes  INTEGER NOT NULL DEFAULT 0,
    state           TEXT NOT NULL,
    started_utc     TEXT NOT NULL,
    completed_utc   TEXT
);

CREATE TABLE permissions (
    id              TEXT PRIMARY KEY,
    profile_id      TEXT NOT NULL REFERENCES profiles(id) ON DELETE CASCADE,
    origin          TEXT NOT NULL,
    permission_kind TEXT NOT NULL,
    decision        TEXT NOT NULL,
    updated_utc     TEXT NOT NULL,
    UNIQUE(profile_id, origin, permission_kind)
);

CREATE TABLE settings (
    scope_key       TEXT NOT NULL,
    setting_key     TEXT NOT NULL,
    value_json      TEXT NOT NULL,
    updated_utc     TEXT NOT NULL,
    PRIMARY KEY(scope_key, setting_key)
);

CREATE TABLE feature_flags (
    feature_id      TEXT PRIMARY KEY,
    enabled         INTEGER NOT NULL DEFAULT 0,
    edition_min     TEXT NOT NULL DEFAULT 'Free',
    config_json     TEXT,
    updated_utc     TEXT NOT NULL
);

CREATE TABLE audit_logs (
    id              INTEGER PRIMARY KEY AUTOINCREMENT,
    actor           TEXT NOT NULL,
    action          TEXT NOT NULL,
    target          TEXT NOT NULL,
    detail_json     TEXT,
    created_utc     TEXT NOT NULL
);
