---
title: InkCanvas
route: /InkCanvas
icon: InkingTool
---

# InkCanvas

>[!Warning] Experimental: these components are new and their API may change.

## Introduction
`FluentInkCanvas` is a drawing surface that collects pen, mouse and touch input as vector strokes.
The `ToolbarTemplate` renders `FluentButton` elements above the canvas. The canvas is passed as context, so buttons can call `SetToolAsync` and `ClearAsync` and read `ActiveTool`.

## Draw and configure an InkCanvas
Choose which input devices draw, the ink color and stroke width, and toggle inking.

{{ InkCanvasDefault }}

## Choose which tools appear in the ToolbarTemplate
Select the visible tools and the active tool. The ballpoint pen is always available.

{{ InkToolbarTools }}

## Save, clear, and restore ink strokes
Strokes are available as data and can be restored later.

{{ InkSaveRestore }}
