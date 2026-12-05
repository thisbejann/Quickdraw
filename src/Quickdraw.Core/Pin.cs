namespace Quickdraw.Core;

/// <summary>An App placed on the Pinned Page. AppId is what <see cref="WindowInfo.AppId"/> holds, and is what launches it.</summary>
public sealed record Pin(string AppId, string Name);
