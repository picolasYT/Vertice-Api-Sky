param([ValidateSet('listen','speak','continuous')][string]$Mode,[string]$Text='')
$ErrorActionPreference='Stop'
[Console]::InputEncoding = [System.Text.UTF8Encoding]::new($false)
[Console]::OutputEncoding = [System.Text.UTF8Encoding]::new($false)
Add-Type -AssemblyName System.Speech
if ($Mode -eq 'speak') {
  $s=New-Object System.Speech.Synthesis.SpeechSynthesizer
  try { $v=$s.GetInstalledVoices() | Where-Object {$_.Enabled -and $_.VoiceInfo.Culture.TwoLetterISOLanguageName -eq 'es'} | Select-Object -First 1
    if ($v) {$s.SelectVoice($v.VoiceInfo.Name)}
    $s.Speak([Console]::In.ReadToEnd())
  } finally {$s.Dispose()}
} elseif ($Mode -eq 'continuous') {
  $assembly=[System.Speech.Recognition.SpeechRecognitionEngine].Assembly.Location
  Add-Type -ReferencedAssemblies $assembly -TypeDefinition @'
using System;
using System.Threading;
using System.Speech.Recognition;
public static class SkyRecognizer {
  public static void Listen() {
    RecognizerInfo recognizer=null;
    foreach(var r in SpeechRecognitionEngine.InstalledRecognizers()) if(r.Culture.TwoLetterISOLanguageName=="es") {recognizer=r;break;}
    if(recognizer==null) throw new InvalidOperationException("Instala el reconocimiento de voz de Windows en espanol.");
    using(var engine=new SpeechRecognitionEngine(recognizer))
    using(var finished=new ManualResetEvent(false)) {
      engine.LoadGrammar(new DictationGrammar());
      engine.SetInputToDefaultAudioDevice();
      engine.EndSilenceTimeout=TimeSpan.FromMilliseconds(450);
      engine.EndSilenceTimeoutAmbiguous=TimeSpan.FromMilliseconds(800);
      engine.SpeechHypothesized += delegate(object o, SpeechHypothesizedEventArgs e) {Console.WriteLine("P:"+e.Result.Text.Replace("\r"," ").Replace("\n"," "));Console.Out.Flush();};
      engine.SpeechRecognized += delegate(object o, SpeechRecognizedEventArgs e) {if(e.Result.Confidence>=0.35) {Console.WriteLine("F:"+e.Result.Text.Replace("\r"," ").Replace("\n"," "));Console.Out.Flush();}};
      engine.RecognizeCompleted += delegate {finished.Set();};
      engine.RecognizeAsync(RecognizeMode.Multiple);
      finished.WaitOne();
    }
  }
}
'@
  [SkyRecognizer]::Listen()
} else {
  $all=[System.Speech.Recognition.SpeechRecognitionEngine]::InstalledRecognizers()
  $r=$all | Where-Object {$_.Culture.TwoLetterISOLanguageName -eq 'es'} | Select-Object -First 1
  if (!$r) { throw 'No hay un reconocedor de español instalado. Instalá el reconocimiento de voz de Windows en Configuración > Hora e idioma > Idioma y región.' }
  $e=New-Object System.Speech.Recognition.SpeechRecognitionEngine($r)
  try { $e.LoadGrammar((New-Object System.Speech.Recognition.DictationGrammar)); $e.SetInputToDefaultAudioDevice()
    $e.InitialSilenceTimeout=[TimeSpan]::FromSeconds(8); $e.EndSilenceTimeout=[TimeSpan]::FromMilliseconds(850)
    $result=$e.Recognize([TimeSpan]::FromSeconds(15))
    if ($result) {[Console]::WriteLine($result.Text)}
  } finally {$e.Dispose()}
}