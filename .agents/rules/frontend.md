# Frontend rules (React / TypeScript)

Also load `general.md` and `testing.md`; for UI changes also `ux.md`.

## State
- Prefer state, props, callbacks and context to pass or react to values.
- `useRef` is a last resort: only for imperative DOM access or mutable values that must not trigger a rerender.
