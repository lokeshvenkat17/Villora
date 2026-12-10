# infra

- `compose/` runs local PostgreSQL for development. See [local setup](../docs/operations/local-setup.md).
- `containers/` and `deployment/` are intentionally absent. Render/Neon deployment configuration
  (task 1.11) needs provider accounts and is a separate approved slice. Nothing here creates cloud
  resources.
