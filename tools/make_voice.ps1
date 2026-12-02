# Genera las narraciones de las historias con las voces de Windows (provisional; luego Piper).
# Uso: powershell -ExecutionPolicy Bypass -File tools/make_voice.ps1
# Los textos deben coincidir con StoryDirector.cs (Siege = story1741, Iguanas = storyiguana).
# Guardado en UTF-8 con BOM: PowerShell 5.1 lee como ANSI los scripts sin BOM y dañaría los acentos.
Add-Type -AssemblyName System.Speech
$out = Join-Path $PSScriptRoot "..\kiosk-unity\Assets\MM\Resources\Audio"
New-Item -ItemType Directory -Force $out | Out-Null
$stories = [ordered]@{
  story1741 = @{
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
  storyiguana = @{
    es = @(
      "¡Cuidado arriba! En el Parque del Centenario de Cartagena viven muchísimas iguanas... y a veces caen de los árboles.",
      "Pasan el día tomando el sol en las ramas y bajan a comer hojas y flores. Son tranquilas: mírala, pero no la molestes.",
      "Otro tesoro del Caribe colombiano es el sombrero vueltiao, tejido a mano por el pueblo zenú con fibra de caña flecha.",
      "Entre más vueltas tiene su trenza, más fino es. ¡Atrápalo, es para ti!"
    )
    en = @(
      "Look up! Lots of iguanas live in Cartagena's Centenario Park... and sometimes they fall from the trees.",
      "They spend the day sunbathing on the branches and come down to eat leaves and flowers. They are calm: watch, but don't bother them.",
      "Another treasure of the Colombian Caribbean is the sombrero vueltiao, hand-woven by the Zenu people from caña flecha fiber.",
      "The more turns its braid has, the finer it is. Catch it, it's for you!"
    )
  }
}
$voices = @{ es = "Microsoft Helena Desktop"; en = "Microsoft Zira Desktop" }
foreach ($id in $stories.Keys) {
  foreach ($lang in @("es", "en")) {
    $s = New-Object System.Speech.Synthesis.SpeechSynthesizer
    $s.SelectVoice($voices[$lang])
    $s.Rate = -1
    $lines = $stories[$id][$lang]
    for ($i = 0; $i -lt $lines.Count; $i++) {
      $f = Join-Path $out ("{0}_{1}_{2}.wav" -f $id, $lang, $i)
      $s.SetOutputToWaveFile($f)
      $s.Speak($lines[$i])
      $s.SetOutputToNull()
      "{0}  {1:N0} KB" -f (Split-Path $f -Leaf), ((Get-Item $f).Length / 1KB)
    }
    $s.Dispose()
  }
}
