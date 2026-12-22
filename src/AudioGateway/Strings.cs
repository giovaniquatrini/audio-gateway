using System.Globalization;

namespace AudioGateway;

public static class Strings
{
    private static readonly bool Pt = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "pt";
    private static string T(string en, string pt) => Pt ? pt : en;

    public static string Devices => T("Devices", "Aparelhos");
    public static string SettingsTab => T("Settings", "Ajustes");
    public static string Speaker => T("Speaker", "Alto-falante");
    public static string Microphone => T("Microphone", "Microfone");
    public static string Working => T("Working", "Funcionando");
    public static string Attention => T("Something needs your attention", "Algo precisa da sua atenção");
    public static string SpeakerCableMissing => T("Virtual speaker not found. Install Hi-Fi Cable or choose another one in Settings.", "Alto-falante virtual não encontrado. Instale o Hi-Fi Cable ou escolha outro em Ajustes.");
    public static string MicCableMissing => T("Virtual microphone not found. Install VB-CABLE or choose another one in Settings.", "Microfone virtual não encontrado. Instale o VB-CABLE ou escolha outro em Ajustes.");
    public static string NoDevice => T("No device connected.", "Nenhum aparelho conectado.");
    public static string DeviceFailed => T("Could not open this device: ", "Não foi possível abrir este aparelho: ");
    public static string StartWithWindows => T("Start with Windows", "Abrir com o Windows");
    public static string StartWithWindowsHint => T("Apps have no sound while Audio Gateway is closed.", "Com o Audio Gateway fechado, os programas ficam sem som.");
    public static string Hotkeys => T("Hotkeys", "Atalhos");
    public static string NextSpeaker => T("Next speaker", "Próximo alto-falante");
    public static string NextMicrophone => T("Next microphone", "Próximo microfone");
    public static string HotkeyHint => T("Click and press the new keys", "Clique e aperte as novas teclas");
    public static string PressKeys => T("Press the keys...", "Aperte as teclas...");
    public static string HotkeyInUse => T("A hotkey is already in use by another app.", "Um dos atalhos já está em uso por outro programa.");
    public static string InRotation => T("Devices in quick switching (tray panel and hotkeys)", "Aparelhos da troca rápida (painel e atalhos)");
    public static string VirtualCables => T("Virtual cables", "Cabos virtuais");
    public static string VirtualSpeaker => T("Virtual speaker", "Alto-falante virtual");
    public static string VirtualMic => T("Virtual microphone cable", "Cabo do microfone virtual");
    public static string Open => T("Open", "Abrir");
    public static string OpenWindow => T("Open Audio Gateway", "Abrir o Audio Gateway");
    public static string Exit => T("Exit", "Sair");
    public static string Close => T("Close", "Fechar");
}
