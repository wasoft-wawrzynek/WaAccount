# General rules

Apply to every layer. Language of files: `AGENTS.md` hard rules.

## Documentation
- Documentation files (`*.md`) cover only general ideas, key concepts and architecture; never a single class, controller or function. Docs must not outgrow the code.
- Update existing documentation when a code change affects it.

## Comments
- No comments that explain a single line of logic; code should be self-explanatory.

## API/FE contracts
- Use enums, not strings, when values come from a known closed set.
- If a DTO repeats the same group of fields in several places, extract the group into a nested sub-type instead of flattening parallel properties.
- Don't use "Dto" suffix on DTO class names.
