# LESS to CSS conversion notes

## Converted files
- `AnimationMixins.less` -> `AnimationMixins.css`
  - Converted to valid CSS utility classes with fallback custom properties.
- `ArkMedlemMobile.less` -> `ArkMedlemMobile.css`
  - Replaced removed flex alignment mixin placeholders with explicit CSS declarations.
- `ArkSiteMobile.less` -> `ArkSiteMobile.css`
- `BoxMixins.less` -> `BoxMixins.css`
  - Converted to valid CSS utility classes with fallback custom properties.
- `constants.less` -> `constants.css`
  - Mixin declarations were represented as reusable CSS utility classes.
- `DiverseMixins.less` -> `DiverseMixins.css`
  - Converted to valid CSS utility classes; placeholder mixin output was flattened.
- `FlexboxMixins.less` -> `FlexboxMixins.css`
  - Converted to valid CSS utility classes with fallback custom properties.
- `fonts.less` -> `fonts.css`
- `generelt.less` -> `generelt.css`
- `Logbog.less` -> `Logbog.css`
  - Header font mixin usage replaced with explicit CSS declarations.
- `LogbogGenerelt.less` -> `LogbogGenerelt.css`
- `LogbogKlient.less` -> `LogbogKlient.css`
  - User-select mixin usage replaced with explicit CSS declarations.
- `LogbogKlientGenerelt.less` -> `LogbogKlientGenerelt.css`
  - User-select mixin usage replaced with explicit CSS declarations.
- `LogbogKlientSite.less` -> `LogbogKlientSite.css`
- `LogbogKlientSiteMobile.less` -> `LogbogKlientSiteMobile.css`
- `LogbogStatistik.less` -> `LogbogStatistik.css`
  - Header font mixin usage replaced with explicit CSS declarations.
- `nanoscroller.less` -> `nanoscroller.css`
- `reset.less` -> `reset.css`
- `ScrollBar.less` -> `ScrollBar.css`
  - Converted from selector interpolation to valid nested `.scrollbar` CSS utility output.
- `ScrollBarMixins.less` -> `ScrollBarMixins.css`
  - Converted from selector interpolation to valid nested `.scrollbar` CSS utility output.

## Notes
- Imports were extension-updated from `.less` to `.css` where present.
- LESS variables were converted to `:root` CSS custom properties per file and usages replaced with `var(--name)`.
- LESS-only artifacts (`//` comments, `@{...}` interpolation, and removed mixin placeholders) were removed from generated `.css` files.
