using System.Threading.Channels;

using AguasMirador.Share.DtoModels.HandySync;

namespace AguasMirador.API.Services.Handy;

/// <summary>Tipo de trabajo encolado para el worker Handy.</summary>
public enum HandyWorkKind
{
	Sync = 0,
	Probe = 1
}

/// <summary>Item de trabajo (sync o probe).</summary>
public sealed class HandyWorkItem
{
	public HandyWorkKind Kind { get; init; }
	public DtoSyncHandyNow? Sync { get; init; }
	public DtoProbeHandyAll? Probe { get; init; }
}

/// <summary>
/// Cola en memoria para sync/probe Handy en segundo plano.
/// Capacidad 1: si ya hay trabajo pendiente o en curso, se rechaza el encolado.
/// </summary>
public sealed class HandySyncWorkQueue
{
	private readonly Channel<HandyWorkItem> _channel =
		Channel.CreateBounded<HandyWorkItem>(new BoundedChannelOptions(1)
		{
			FullMode = BoundedChannelFullMode.Wait,
			SingleReader = true,
			SingleWriter = false
		});

	private int _pendingOrRunning;

	/// <summary>True si hay un job encolado o ejecutándose.</summary>
	public bool IsBusy => Volatile.Read(ref _pendingOrRunning) != 0;

	/// <summary>Encola sync. False si ya hay trabajo.</summary>
	public bool TryEnqueue(DtoSyncHandyNow request) =>
		TryEnqueueCore(new HandyWorkItem { Kind = HandyWorkKind.Sync, Sync = request });

	/// <summary>Encola probe exhaustivo. False si ya hay trabajo.</summary>
	public bool TryEnqueueProbe(DtoProbeHandyAll request) =>
		TryEnqueueCore(new HandyWorkItem { Kind = HandyWorkKind.Probe, Probe = request });

	private bool TryEnqueueCore(HandyWorkItem item)
	{
		if (Interlocked.CompareExchange(ref _pendingOrRunning, 1, 0) != 0)
		{
			return false;
		}

		if (!_channel.Writer.TryWrite(item))
		{
			Interlocked.Exchange(ref _pendingOrRunning, 0);
			return false;
		}

		return true;
	}

	/// <summary>Lee el siguiente trabajo.</summary>
	public ValueTask<HandyWorkItem> DequeueAsync(CancellationToken ct) =>
		_channel.Reader.ReadAsync(ct);

	/// <summary>Marca el job actual como terminado.</summary>
	public void MarkCompleted() => Interlocked.Exchange(ref _pendingOrRunning, 0);
}
