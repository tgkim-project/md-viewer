---
title: Sample document
author: MD Viewer
---

# MD Viewer sample

This document shows what **MD Viewer** can render: *italic*, ~~strikethrough~~, `inline code`, ==highlight==, <kbd>Ctrl</kbd>+<kbd>O</kbd> :smile:

## Lists

- Unordered list
  - Nested item
- [x] Done
- [ ] To do

1. First
2. Second

## Tables

| Feature | Supported | Notes |
|:--------|:---------:|------:|
| GFM tables | ✅ | Column alignment |
| Task lists | ✅ | Read-only |
| Syntax highlighting | ✅ | highlight.js |
| Live reload | ✅ | On file save |

## Code

```csharp
public static string Hello(string name)
{
    // comment
    return $"Hello, {name}!";
}
```

```python
def fib(n: int) -> int:
    return n if n < 2 else fib(n - 1) + fib(n - 2)
```

## Alerts

> [!NOTE]
> Useful information.

> [!WARNING]
> Something that needs attention.

> A regular blockquote.

## Images and links

![Logo](images/logo.svg)

- [Go to another document](other.md)
- [A heading in another document](other.md#두-번째-제목)
- [The tables section of this document](#tables)
- [External link](https://github.com/tgkim-project/md-viewer)

## Footnotes

A footnote example.[^1]

[^1]: The footnote text.

### Definition list

Term
:   The definition of the term.
