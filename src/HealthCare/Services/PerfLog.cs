using System.Diagnostics;

namespace HealthCare.Services;

/// <summary>
/// GEÇİCİ ölçüm (performans dalı): telefondaki gecikmenin nerede olduğunu bulmak için süreleri logcat'e "HC-PERF"
/// etiketiyle yazar. Release derlemesinde de çalışsın diye Debug.WriteLine değil Android günlüğü kullanılıyor.
/// Ölçüm bitince silinecek. Okumak için: adb logcat -s HC-PERF
/// </summary>
public static class PerfLog
{
	public static void Write(string message)
	{
#if ANDROID
		Android.Util.Log.Info("HC-PERF", message);
#endif
	}

	/// <summary>Bir işin süresini ölçer: using bloğu bitince yazar.</summary>
	public static IDisposable Measure(string name) => new Scope(name);

	/// <summary>
	/// Ekranın gerçekten çizildiği anı yakalar: bir sonraki karenin çizimi bittikten sonra çalışır. Görünümler kurulduktan
	/// sonra ölçüm (layout) ve çizim ayrı bir turda yapıldığı için yalnızca kurulum süresi kullanıcının beklediği süreyi göstermez.
	/// </summary>
	public static void AfterNextFrame(string name, Stopwatch since)
	{
#if ANDROID
		// İlk geri çağrı bir sonraki karenin başında gelir; o karenin ölçüm ve çizimi ondan sonra yapılır. İkinci geri çağrı
		// bir sonraki karenin başında geldiğinde önceki kare çizilmiş olur.
		Android.Views.Choreographer.Instance!.PostFrameCallback(new FrameCallback(() =>
			Android.Views.Choreographer.Instance!.PostFrameCallback(new FrameCallback(() =>
				Write($"{name}: ekrana çizildi {since.ElapsedMilliseconds} ms")))));
#endif
	}

	private sealed class Scope(string name) : IDisposable
	{
		private readonly Stopwatch _watch = Stopwatch.StartNew();

		public void Dispose() => Write($"{name}: {_watch.ElapsedMilliseconds} ms");
	}

#if ANDROID
	private sealed class FrameCallback(Action action) : Java.Lang.Object, Android.Views.Choreographer.IFrameCallback
	{
		public void DoFrame(long frameTimeNanos) => action();
	}
#endif
}
