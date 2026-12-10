using System.Threading.Channels;

using AguasMirador.Share.DtoModels.HandySync;

namespace AguasMirador.API.Services.Handy;

/// <summary>
/// Cola en memoria para disparar sync Handy en segundo plano (no depende del CancellationToken del HTTP).
/// Capacidad 1: si ya hay trabajo pendiente o en curso, se rechaza el encolado.
/// </summary>
public sealed class HandySyncWorkQueue
{
	private readonly Channel<DtoSyncHandyNow> _channel =
		Channel.CreateBounded<DtoSyncHandyNow>(new BoundedChannelOptions(1)
		{
			FullMode = BoundedChannelFullMode.Wait,
			SingleReader = true,
			SingleWriter = false
		});

	private int _pendingOrRunning;

	/// <summary>True si hay un job encolado o ejecutándose.</summary>
	public bool IsBusy => Volatile.Read(ref _pendingOrRunning) != 0;

	/// <summary>
	/// Intenta encolar una sync. False si ya hay una en cola/ejecución.
	/// </summary>
	public bool TryEnqueue(DtoSyncHandyNow request)
	{
		if (Interlocked.CompareExchange(ref _pendingOrRunning, 1, 0) != 0)
		{
			return false;
		}

		if (!_channel.Writer.TryWrite(request))
		{
			Interlocked.Exchange(ref _pendingOrRunning, 0);
			return false;
		}

		return true;
	}

	/// <summary>Lee el siguiente trabajo (bloquea hasta que haya uno o se cancele).</summary>
	public ValueTask<DtoSyncHandyNow> DequeueAsync(CancellationToken ct) =>
		_channel.Reader.ReadAsync(ct);

	/// <summary>Marca el job actual como terminado (permite encolar otro).</summary>
	public void MarkCompleted() => Interlocked.Exchange(ref _pendingOrRunning, 0);
}
