param([ValidateSet('listen','speak')][string]$Mode,[string]$Text='')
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