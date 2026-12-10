# Credora Staff Portal

Angular 22 staff portal styled with Tailwind CSS 4. Semantic color utilities
(`bg-background`, `text-foreground`, `bg-primary`, etc.) map to live theme
variables so light/dark modes and custom color schemes update consistently.

## Development

```bash
npm start
```

## Build

```bash
npm run build
```

Tailwind is configured through `.postcssrc.json`. Add reusable semantic color
tokens in `src/styles.css` and use utility classes in templates.
