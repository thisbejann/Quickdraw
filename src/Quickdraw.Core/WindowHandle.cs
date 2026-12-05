namespace Quickdraw.Core;

/// <summary>Opaque identifier of a top-level window; only the App layer knows what it wraps.</summary>
public readonly record struct WindowHandle(nint Value);
