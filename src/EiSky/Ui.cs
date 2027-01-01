using System.Globalization;

namespace EiSky;

static class Ui
{
    static bool Portuguese => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="pt";
    public static string Label(string pt,string en) => Portuguese?pt:en;
    public static string Status(string s)
    {
        if (Portuguese) return s;
        return s switch {
            "Iniciando" => "Starting",
            "Pausado" => "Paused",
            "Sessão bloqueada" => "Session locked",
            "Aguardando Ei Sky ou Hey Sky" => "Listening for Ei Sky or Hey Sky",
            "Frase reconhecida. Teste local concluído" => "Phrase detected. Local test complete",
            "Chamando o Skydive" => "Opening Skydive",
            "O Skydive já está ouvindo" => "Skydive is already listening",
            "O Skydive está ouvindo" => "Skydive is listening",
            "Conclua a configuração no Skydive" => "Finish setting up Skydive",
            "Ativação dispensada" or "Cancelado" => "Activation cancelled",
            "Não foi possível abrir o Skydive" => "Could not open Skydive",
            _ when s.StartsWith("Confira o botão") => s.Replace("Confira o botão do Skydive (código", "Check the Skydive button (code"),
            _ when s.StartsWith("O Skydive não iniciou") => s.Replace("O Skydive não iniciou a voz (código","Skydive did not start listening (code"),
            _ when s.StartsWith("Falha no microfone") => "Microphone error. Retrying in 5 seconds",
            _ when s.StartsWith("Erro ao iniciar") => "Could not start the detector",
            _ => s
        };
    }
}
