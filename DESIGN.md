# CmdPal JetBrains Extension - Design Document

## Overview
This extension adds JetBrains project discovery to CmdPal by reading the IDEs' local config files. It focuses on recent-project discovery, fast search, and launching projects in the correct JetBrains IDE without requiring the IDE to be running.

Primary IDE support:
- IntelliJ IDEA
- PyCharm
- WebStorm
- Rider

## Goals
- Discover recent JetBrains projects from local config files on Windows.
- Provide a searchable project list in CmdPal with IDE tags.
- Launch projects in the correct JetBrains IDE.
- Offer context actions (copy path, open folder, open terminal).

## Non-Goals
- IPC integration with running IDEs.
- Deep IDE features (debugging, symbols, run configurations).
- Editing JetBrains config files.

## User Experience
### Root Command
- JetBrains Projects

### JetBrains Projects Page
Each item displays:
- Project name
- Full path
- IDE tag (IntelliJ IDEA, PyCharm, WebStorm, Rider)

Actions:
- Enter: Open project in the IDE
- Context menu:
  - Copy path
  - Open folder
  - Open terminal

## Architecture
The extension is a local filesystem reader and launcher with no IPC.

### High-Level Components
1. Project Discovery
   - Scan `%APPDATA%\JetBrains\<IDE><version>\options\recentProjects.xml`.
   - Extract recent project paths.
   - Normalize and deduplicate per IDE.

2. Project Search Page
   - In-memory search filtering by name/path/IDE.
   - Fast refresh from cached discovery data.

3. IDE Locator + Launcher
   - Locate IDE executables from:
     - JetBrains Toolbox installs (`%LOCALAPPDATA%\JetBrains\Toolbox\apps\...`).
     - `%PROGRAMFILES%\JetBrains\...` fallbacks.
   - Launch IDE with project path.

4. Context Actions
   - Copy path to clipboard.
   - Open in Explorer.
   - Open terminal (Windows Terminal preferred, cmd fallback).

## Data Flow
- CmdPal opens the JetBrains Projects page.
- Extension loads recent project list from config files (cached for short TTL).
- Search updates filter results on the fly.
- Selecting a project invokes the IDE launcher.

## Compatibility
- Windows-only for initial release.
- Supports IntelliJ IDEA, PyCharm, WebStorm, and Rider config directories.

## Security
- Reads local config files only.
- Launches IDE executables from trusted local install paths.
- No network or IPC required.

## Testing Strategy
- Unit tests for parsing `recentProjects.xml` and path normalization.
- Integration tests for project discovery on sample config files.
- Manual QA for launching each IDE from Toolbox and Program Files installs.

## Open Questions
- Which IDE versions should be considered minimum supported?
- Should we expose a “Rescan” command or always refresh on open?
- Should missing projects be hidden or shown with a warning tag?

## Rollout Plan
- Phase 1: Recent projects discovery + open project.
- Phase 2: Context actions (copy path, open folder, open terminal).
- Phase 3: Optional enhancements (last opened timestamps, IDE icons).
