# Genera la narración de "Viaje a 1741" con las voces de Windows (provisional; luego Piper).
# Uso: powershell -ExecutionPolicy Bypass -File tools/make_voice.ps1
# Los textos deben coincidir con StoryDirector.cs
Add-Type -AssemblyName System.Speech
$out = Join-Path $PSScriptRoot "..\kiosk-unity\Assets\MM\Resources\Audio"
New-Item -ItemType Directory -Force $out | Out-Null
$story = @{
  es = @(
    "Año mil setecientos cuarenta y uno. Una flota de casi doscientos barcos aparece frente a Cartagena de Indias.",
    "El almirante inglés Edward Vernon viene a conquistar la ciudad más fortificada del Caribe.",
    "Desde el Castillo de San Felipe, Blas de Lezo y la gente de Cartagena resisten durante semanas.",
    "Las murallas que hoy recorres fueron testigos de esa defensa.",
    "Hoy, tú también eres parte de su historia."
  )
  en = @(
    "The year is seventeen forty-one. A fleet of almost two hundred ships appears off Cartagena de Indias.",
    "English admiral Edward Vernon comes to conquer the most fortified city in the Caribbean.",
    "From San Felipe Castle, Blas de Lezo and the people of Cartagena resist for weeks.",
    "The walls you walk today witnessed that defense.",
    "Today, you are also part of its history."
  )
}
$voices = @{ es = "Microsoft Helena Desktop"; en = "Microsoft Zira Desktop" }
foreach ($lang in $story.Keys) {
  $s = New-Object System.Speech.Synthesis.SpeechSynthesizer
  $s.SelectVoice($voices[$lang])
  $s.Rate = -1
  for ($i = 0; $i -lt $story[$lang].Count; $i++) {
    $f = Join-Path $out ("story1741_{0}_{1}.wav" -f $lang, $i)
    $s.SetOutputToWaveFile($f)
    $s.Speak($story[$lang][$i])
    $s.SetOutputToNull()
    "{0}  {1:N0} KB" -f (Split-Path $f -Leaf), ((Get-Item $f).Length / 1KB)
  }
  $s.Dispose()
}
