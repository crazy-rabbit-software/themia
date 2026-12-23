namespace Themia.Core.Widgets;

/// <summary>
/// [S-3201] One frame of the shared loopback capture: the spectrum's bands, settled. Shared between subscribers: read it, never keep or
/// change it.
/// </summary>
/// <param name="Bands"><see cref="Spectrum.Bands"/> levels, 0..1.</param>
public sealed record AudioFrame(float[] Bands);
