using System.ComponentModel;
using System.Runtime.CompilerServices;
using Avalonia.Media;
using Avalonia.Threading;
using Exxeguttor.App.Services;
using Exxeguttor.UI.i18n;
using Exxeguttor.UI.Services;

namespace Exxeguttor.UI.ViewModels;

/// <summary>
/// Semáforo de versión: verde si esta es la última release de GitHub, ámbar si hay una más nueva. Sin conexión (o si
/// GitHub no responde) no muestra nada (<see cref="HasInfo"/> = false). Lo comparten la barra superior de la ventana
/// principal y «Acerca de». La consulta es una sola petición a la API pública de releases (<see cref="UpdateCheck"/>).
/// </summary>
public sealed class UpdateIndicator : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    private void Raise([CallerMemberName] string? n = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));

    private static readonly IBrush Green = new SolidColorBrush(Color.Parse("#2E9E5B"));
    private static readonly IBrush Amber = new SolidColorBrush(Color.Parse("#E0A100"));

    private readonly LocalizationService _loc;
    private UpdateCheckResult? _result;
    private bool _checking;

    public UpdateIndicator(LocalizationService loc)
    {
        _loc = loc;
        _loc.PropertyChanged += (_, _) => Raise(nameof(Text));   // el texto cambia con el idioma de la interfaz
    }

    public bool HasInfo => _result is { Status: not UpdateStatus.Unknown };
    public bool IsAvailable => _result?.Status == UpdateStatus.UpdateAvailable;
    public string Text => !HasInfo ? "" : IsAvailable
        ? string.Format(_loc["About_UpdateAvailable"], _result!.LatestVersion)
        : _loc["About_UpToDate"];
    public IBrush Brush => IsAvailable ? Amber : Green;

    /// <summary>Consulta si todavía no hay respuesta. Con respuesta no vuelve a pedir en la sesión; sin conexión
    /// se reintenta la próxima vez que se llame (p. ej. al abrir «Acerca de»).</summary>
    public async Task EnsureCheckedAsync()
    {
        if (_checking || HasInfo) return;
        _checking = true;
        try
        {
            var result = await UpdateCheck.CheckAsync(AppInfo.Version);
            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                _result = result;
                Raise(nameof(HasInfo)); Raise(nameof(IsAvailable)); Raise(nameof(Text)); Raise(nameof(Brush));
            });
        }
        finally { _checking = false; }
    }
}
