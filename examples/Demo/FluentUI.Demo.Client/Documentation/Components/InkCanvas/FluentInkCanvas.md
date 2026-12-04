---
title: InkCanvas / InkToolbar
route: /InkCanvas
icon: InkingTool
---

# InkCanvas / InkToolbar

>[!Warning] Experimental: these components are new and their API may change.

## Introduction
`FluentInkCanvas` is a drawing surface that collects pen, mouse and touch input as vector strokes.
`FluentInkToolbar` offers a ballpoint pen, a pencil, a highlighter and an eraser, and can be linked to a canvas with `TargetId`.

## Draw and configure an InkCanvas
Choose which input devices draw, the ink color and stroke width, and toggle inking.

{{ InkCanvasDefault }}

## Choose which tools appear in an InkToolbar
Select the visible tools and the active tool. The ballpoint pen is always available.

{{ InkToolbarTools }}

## Save, clear, and restore ink strokes
Strokes are available as data and can be restored later.

{{ InkSaveRestore }}
