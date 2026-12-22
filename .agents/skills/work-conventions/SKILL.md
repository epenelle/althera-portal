---
name: work-conventions
description: Follow this repository's conventions when starting and completing development work.
---

# Work conventions

Use this workflow before implementing a repository task:

1. Check the current repository state and preserve any existing user changes. Do not reset, clean, or overwrite them.
2. Fetch the latest `main` from the repository's configured remote and use `origin/main` as the base. If the remote is named differently, use its `main` tracking branch. If fetching is unavailable, report that and do not claim the checkout is current.
3. Create a task-specific branch and Git worktree at `.worktrees/<task-name>`, based on the fetched `main`. For example:

   ```sh
   git fetch origin main
   git worktree add -b feat/123-add-search .worktrees/123-add-search origin/main
   ```

   Name branches `type/issuenumber-shortdescription`, such as `feat/123-add-search` or `fix/456-handle-empty-results`. Use the issue number when one exists.

4. Do the task's implementation, checks, and commits in that worktree. Keep the primary checkout untouched.
5. Use Conventional Commits for commit messages, for example `feat(search): add search filters` or `fix(api): handle empty results`.
6. Use a concise, self descriptive PR title that starts with a Conventional Commit type and scope, for example `feat(search): add search filters`.
7. If the target worktree or branch already exists, inspect it and choose a unique task name or resume it only when it clearly belongs to the current task. Never remove an existing worktree to make room.
8. Keep `.worktrees/` ignored by Git. Leave the task worktree available for review unless the user asks to remove it.

For documentation-only edits to this workflow itself, edit the primary checkout as needed to establish the convention. For other tasks, use the worktree workflow above.
