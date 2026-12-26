#:property PublishAot=false
// Generates src/SlinkyEscape/Content/Lang/{en,pt-BR,es,it,de}.json from the table below.
// Every text lives in one place with all five languages side by side, so a key can never be
// added to one language and forgotten in another. Run from the repository root:
//
//     dotnet run scripts/generate-texts.cs
//
// Rules (checked by the tests): Latin-1 characters only (the fonts have nothing else), and
// placeholders {0}, {1}... must match across languages.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;

var codes = new[] { "en", "pt-BR", "es", "it", "de" };

// Key, English, Portuguese (Brazil), Spanish, Italian, German.
var texts = new (string Key, string En, string Pt, string Es, string It, string De)[]
{
    ("language.choose", "Choose your language", "Escolha seu idioma", "Elige tu idioma", "Scegli la tua lingua", "Wähle deine Sprache"),

    // Main menu.
    ("menu.subtitle", "No cage can hold my hunger", "Nenhuma gaiola segura a minha fome", "Ninguna jaula detiene mi hambre", "Nessuna gabbia ferma la mia fame", "Kein Käfig hält meinen Hunger auf"),
    ("menu.story", "Story", "História", "Historia", "Storia", "Geschichte"),
    ("menu.quickPlay", "Quick play", "Jogo rápido", "Partida rápida", "Partita veloce", "Schnelles Spiel"),
    ("menu.shop", "Shop", "Loja", "Tienda", "Negozio", "Laden"),
    ("menu.options", "Options", "Opções", "Opciones", "Opzioni", "Optionen"),
    ("menu.quit", "Quit", "Sair", "Salir", "Esci", "Beenden"),
    ("quit.confirm", "Quit the game?", "Sair do jogo?", "¿Salir del juego?", "Uscire dal gioco?", "Spiel beenden?"),
    ("quit.yes", "Yes, quit", "Sim, sair", "Sí, salir", "Sì, esci", "Ja, beenden"),
    ("quit.no", "Cancel", "Cancelar", "Cancelar", "Annulla", "Abbrechen"),
    ("menu.hint", "Arrows: navigate  ·  Enter: select  ·  Esc: back", "Setas: navegar  ·  Enter: escolher  ·  Esc: voltar", "Flechas: navegar  ·  Enter: elegir  ·  Esc: volver", "Frecce: naviga  ·  Invio: scegli  ·  Esc: indietro", "Pfeile: wählen  ·  Enter: bestätigen  ·  Esc: zurück"),
    ("menu.hint.touch", "Tap: select  ·  Tap again or OK: confirm", "Toque: selecionar  ·  Toque de novo ou OK: confirmar", "Toque: seleccionar  ·  Otro toque u OK: confirmar", "Tocco: seleziona  ·  Altro tocco o OK: conferma", "Tippen: auswählen  ·  Nochmal oder OK: bestätigen"),

    // Options.
    ("options.title", "Options", "Opções", "Opciones", "Opzioni", "Optionen"),
    ("options.language", "Language", "Idioma", "Idioma", "Lingua", "Sprache"),
    ("options.masterVolume", "Master volume", "Volume geral", "Volumen general", "Volume generale", "Gesamtlautstärke"),
    ("options.musicVolume", "Music", "Música", "Música", "Musica", "Musik"),
    ("options.sfxVolume", "Sound effects", "Efeitos sonoros", "Efectos de sonido", "Effetti sonori", "Soundeffekte"),
    ("options.control", "Controls", "Controles", "Controles", "Comandi", "Steuerung"),
    ("options.display", "Display", "Tela", "Pantalla", "Schermo", "Anzeige"),
    ("options.theme", "Theme", "Tema", "Tema", "Tema", "Farbschema"),
    ("options.visualEffects", "Motion effects", "Efeitos de movimento", "Efectos de movimiento", "Effetti di movimento", "Bewegungseffekte"),
    ("options.visualEffects.help", "Screen shake and particles. Turn them off if motion bothers you.", "Tremor de tela e partículas. Desligue se o movimento incomodar.", "Temblor de pantalla y partículas. Desactívalos si el movimiento te molesta.", "Tremolio dello schermo e particelle. Disattivali se il movimento ti disturba.", "Bildschirmwackeln und Partikel. Schalte sie aus, wenn Bewegung dich stört."),
    ("options.on", "On", "Ligado", "Sí", "Sì", "An"),
    ("options.off", "Off", "Desligado", "No", "No", "Aus"),
    ("options.back", "Back", "Voltar", "Volver", "Indietro", "Zurück"),
    ("display.windowed", "Window", "Janela", "Ventana", "Finestra", "Fenster"),
    ("display.fullscreen", "Fullscreen", "Tela cheia", "Pantalla completa", "Schermo intero", "Vollbild"),
    ("theme.Terrarium", "Terrarium", "Terrário", "Terrario", "Terrario", "Terrarium"),
    ("theme.RetroGreen", "Retro green", "Verde retrô", "Verde retro", "Verde retrò", "Retro-Grün"),
    ("theme.Sunset", "Sunset", "Pôr do sol", "Atardecer", "Tramonto", "Sonnenuntergang"),
    ("theme.Paper", "Paper", "Papel", "Papel", "Carta", "Papier"),
    ("control.keyboard", "Keyboard", "Teclado", "Teclado", "Tastiera", "Tastatur"),
    ("control.mouse", "Mouse", "Mouse", "Ratón", "Mouse", "Maus"),
    ("control.gamepad", "Gamepad", "Controle", "Mando", "Gamepad", "Gamepad"),
    ("control.touch", "Touch", "Toque", "Táctil", "Tocco", "Touch"),
    ("control.disconnected", "{0} (not connected)", "{0} (desconectado)", "{0} (desconectado)", "{0} (non collegato)", "{0} (nicht verbunden)"),
    ("control.keyboard.help", "Arrows or WASD: steer  ·  Esc or P: pause", "Setas ou WASD: guiar  ·  Esc ou P: pausa", "Flechas o WASD: dirigir  ·  Esc o P: pausa", "Frecce o WASD: sterza  ·  Esc o P: pausa", "Pfeile oder WASD: lenken  ·  Esc oder P: Pause"),
    ("control.mouse.help", "The snake follows the mouse  ·  Esc or P: pause", "A cobra segue o mouse  ·  Esc ou P: pausa", "La serpiente sigue al ratón  ·  Esc o P: pausa", "Il serpente segue il mouse  ·  Esc o P: pausa", "Die Schlange folgt der Maus  ·  Esc oder P: Pause"),
    ("control.gamepad.help", "Left stick or D-pad: steer  ·  Start: pause", "Analógico ou direcional: guiar  ·  Start: pausa", "Stick izquierdo o cruceta: dirigir  ·  Start: pausa", "Levetta sinistra o croce: sterza  ·  Start: pausa", "Linker Stick oder Steuerkreuz: lenken  ·  Start: Pause"),
    ("control.touch.help", "Swipe anywhere: the snake keeps going that way", "Deslize o dedo em qualquer lugar: a cobra segue para lá", "Desliza el dedo donde quieras: la serpiente sigue hacia allí", "Scorri il dito ovunque: il serpente continua da quella parte", "Irgendwo wischen: Die Schlange kriecht dorthin weiter"),

    // Screenshot and video capture (F2, F3).
    ("capture.screenshotSaved", "Screenshot saved", "Captura de tela salva", "Captura guardada", "Screenshot salvato", "Screenshot gespeichert"),
    ("capture.recordingStarted", "Recording... (F3 to stop)", "Gravando... (F3 para parar)", "Grabando... (F3 para parar)", "Registrazione... (F3 per fermare)", "Aufnahme... (F3 zum Beenden)"),
    ("capture.videoSaved", "Video saved", "Vídeo salvo", "Vídeo guardado", "Video salvato", "Video gespeichert"),
    ("capture.ffmpegMissing", "Recording needs ffmpeg installed", "A gravação precisa do ffmpeg instalado", "La grabación necesita ffmpeg instalado", "La registrazione richiede ffmpeg installato", "Die Aufnahme braucht installiertes ffmpeg"),
    ("capture.failed", "Capture failed", "A captura falhou", "La captura falló", "Cattura non riuscita", "Aufnahme fehlgeschlagen"),
    ("saves.temporary", "Saves are in a temporary folder and may be lost", "Os saves estão em uma pasta temporária e podem se perder", "Las partidas están en una carpeta temporal y pueden perderse", "I salvataggi sono in una cartella temporanea e possono andare persi", "Spielstände liegen in einem temporären Ordner und können verloren gehen"),
    ("debug.hint", "F9: escape  ·  F10: get caught", "F9: fugir  ·  F10: ser pega", "F9: escapar  ·  F10: ser atrapada", "F9: fuga  ·  F10: farsi prendere", "F9: entkommen  ·  F10: erwischt werden"),

    // Pause.
    ("pause.title", "Paused", "Pausado", "Pausa", "Pausa", "Pause"),
    ("pause.resume", "Resume", "Continuar", "Continuar", "Riprendi", "Weiter"),
    ("pause.restart", "Restart", "Recomeçar", "Reiniciar", "Ricomincia", "Neu starten"),
    ("pause.options", "Options", "Opções", "Opciones", "Opzioni", "Optionen"),
    ("pause.quit", "Give up", "Desistir", "Rendirse", "Arrenditi", "Aufgeben"),

    // Story map.
    ("story.title", "Story", "História", "Historia", "Storia", "Geschichte"),
    ("story.needs", "Needs {0} stars", "Exige {0} estrelas", "Pide {0} estrellas", "Servono {0} stelle", "Braucht {0} Sterne"),
    ("story.needs.one", "Needs {0} star", "Exige {0} estrela", "Pide {0} estrella", "Serve {0} stella", "Braucht {0} Stern"),
    ("story.reset", "Reset story progress", "Apagar progresso da história", "Borrar progreso de la historia", "Azzera i progressi", "Fortschritt zurücksetzen"),
    ("story.resetConfirm", "Press again to erase", "Pressione de novo para apagar", "Pulsa otra vez para borrar", "Premi di nuovo per cancellare", "Nochmal drücken zum Löschen"),
    ("story.reset.help", "Erases stars and records. Coins and cosmetics are kept.", "Apaga estrelas e recordes. Moedas e visuais continuam.", "Borra estrellas y récords. Las monedas y los cosméticos se conservan.", "Cancella stelle e record. Monete e accessori restano.", "Löscht Sterne und Rekorde. Münzen und Kosmetik bleiben."),
    ("story.back", "Back", "Voltar", "Volver", "Indietro", "Zurück"),
    ("story.help", "Each stage gives up to three stars: escape, beat the par time, and eat the bonus food before leaving. Stars open new stages.", "Cada fase dá até três estrelas: fugir, bater o tempo-alvo e comer a comida bônus antes de sair. Estrelas abrem novas fases.", "Cada fase da hasta tres estrellas: escapar, batir el tiempo objetivo y comer la comida extra antes de salir. Las estrellas abren nuevas fases.", "Ogni livello dà fino a tre stelle: fuggire, battere il tempo e mangiare il cibo extra prima di uscire. Le stelle aprono nuovi livelli.", "Jede Stufe gibt bis zu drei Sterne: entkommen, die Zielzeit schlagen und vor dem Ausgang das Extrafutter fressen. Sterne öffnen neue Stufen."),
    ("story.locked.help", "Collect {0} stars to open this stage.", "Junte {0} estrelas para abrir esta fase.", "Reúne {0} estrellas para abrir esta fase.", "Raccogli {0} stelle per aprire questo livello.", "Sammle {0} Sterne, um diese Stufe zu öffnen."),
    ("story.locked.help.one", "Collect {0} star to open this stage.", "Junte {0} estrela para abrir esta fase.", "Consigue {0} estrella para abrir esta fase.", "Ottieni {0} stella per aprire questo livello.", "Sammle {0} Stern, um diese Stufe zu öffnen."),
    ("story.secret.help", "Somewhere below the city, something is waiting. Collect more stars to find out.", "Em algum lugar debaixo da cidade, algo espera. Junte mais estrelas para descobrir.", "En algún lugar bajo la ciudad, algo espera. Reúne más estrellas para descubrirlo.", "Da qualche parte sotto la città, qualcosa aspetta. Raccogli più stelle per scoprirlo.", "Irgendwo unter der Stadt wartet etwas. Sammle mehr Sterne, um es herauszufinden."),
    ("story.goal", "Food to open the exit: {0}", "Comida para abrir a saída: {0}", "Comida para la salida: {0}", "Cibo per aprire l'uscita: {0}", "Futter bis zum Ausgang: {0}"),
    ("story.par", "Par time: {0}", "Tempo-alvo: {0}", "Tiempo objetivo: {0}", "Tempo da battere: {0}", "Zielzeit: {0}"),
    ("story.best", "Best score: {0}", "Melhor pontuação: {0}", "Mejor puntuación: {0}", "Miglior punteggio: {0}", "Bestwert: {0}"),
    ("story.bestTime", "Best time: {0}", "Melhor tempo: {0}", "Mejor tiempo: {0}", "Miglior tempo: {0}", "Bestzeit: {0}"),

    // Stages: name, short description (story map) and tips (intro page).
    ("stage.LivingRoom", "Living Room", "Sala de Estar", "Sala de Estar", "Soggiorno", "Wohnzimmer"),
    ("stage.Kitchen", "Kitchen", "Cozinha", "Cocina", "Cucina", "Küche"),
    ("stage.Backyard", "Backyard", "Quintal", "Patio Trasero", "Giardino", "Garten"),
    ("stage.Street", "The Street", "A Rua", "La Calle", "La Strada", "Die Straße"),
    ("stage.Market", "Street Market", "Feira", "Mercadillo", "Mercato", "Wochenmarkt"),
    ("stage.Sewer", "The Sewers", "O Esgoto", "Las Alcantarillas", "Le Fogne", "Die Kanalisation"),
    ("stage.LivingRoom.description", "The terrarium is open and the house is full of snacks. Here, bumps only cost some tail.", "O terrário está aberto e a casa está cheia de petiscos. Aqui, batidas só custam um pedaço da cauda.", "El terrario está abierto y la casa está llena de bocados. Aquí los choques solo cuestan algo de cola.", "Il terrario è aperto e la casa è piena di spuntini. Qui gli urti costano solo un po' di coda.", "Das Terrarium ist offen und das Haus voller Snacks. Hier kostet ein Zusammenstoß nur etwas Schwanz."),
    ("stage.Kitchen.description", "Greasy floors and burners that switch on and off. From now on, any crash ends the escape.", "Chão engordurado e bocas de fogão que ligam e desligam. A partir daqui, qualquer batida acaba com a fuga.", "Suelo grasiento y fogones que se encienden y se apagan. Desde aquí, cualquier choque termina la huida.", "Pavimento unto e fornelli che si accendono e si spengono. Da qui, ogni urto chiude la fuga.", "Fettiger Boden und Herdplatten, die an- und ausgehen. Ab jetzt beendet jeder Zusammenstoß die Flucht."),
    ("stage.Backyard.description", "Sprinklers soak the lawn, roses scratch, and the dog wants to play.", "Irrigadores molham a grama, as roseiras arranham e o cachorro quer brincar.", "Los aspersores mojan el césped, los rosales arañan y el perro quiere jugar.", "Gli irrigatori bagnano il prato, le rose graffiano e il cane vuole giocare.", "Sprenger nässen den Rasen, Rosen kratzen und der Hund will spielen."),
    ("stage.Street.description", "Cars rush along the road. Cross between them, or lose your tail.", "Carros passam voando pela rua. Atravesse entre eles ou perca a cauda.", "Los coches pasan a toda velocidad. Cruza entre ellos o pierde la cola.", "Le auto sfrecciano lungo la strada. Attraversa tra di loro o perdi la coda.", "Autos rasen die Straße entlang. Schlüpf dazwischen durch oder verlier deinen Schwanz."),
    ("stage.Market.description", "Shoppers stroll between the stalls, and the owner brought the dog.", "Fregueses passeiam entre as barracas, e o dono trouxe o cachorro.", "La gente pasea entre los puestos y el dueño trajo al perro.", "La gente passeggia tra le bancarelle e il padrone ha portato il cane.", "Kunden schlendern zwischen den Ständen, und der Besitzer hat den Hund dabei."),
    ("stage.Sewer.description", "Pitch-dark tunnels, slow water, flashlights, and the animal catcher with a very long net.", "Túneis no escuro total, água lenta, lanternas e o agente da zoonoses com uma rede bem comprida.", "Túneles a oscuras, agua lenta, linternas y el cazador de animales con una red muy larga.", "Tunnel bui, acqua lenta, torce e l'accalappiacani con una rete lunghissima.", "Stockdunkle Tunnel, zähes Wasser, Taschenlampen und der Tierfänger mit einem sehr langen Netz."),
    ("stage.LivingRoom.help", "The door on the right opens when your hunger meter is full. The owner is slow here: keep moving and go around him. Bumping into something only costs some tail and one food: the snake stops, then press a free direction.", "A porta da direita abre quando o medidor de fome enche. Aqui o dono é lento: continue se movendo e contorne. Bater só custa um pedaço da cauda e uma comida: a cobra para, e você aperta uma direção livre.", "La puerta de la derecha se abre cuando el medidor de hambre se llena. Aquí el dueño es lento: sigue moviéndote y rodéalo. Chocar solo cuesta algo de cola y una comida: la serpiente se para y pulsas una dirección libre.", "La porta a destra si apre quando la barra della fame è piena. Qui il padrone è lento: continua a muoverti e giragli intorno. Un urto costa solo un po' di coda e un cibo: il serpente si ferma, poi premi una direzione libera.", "Die Tür rechts geht auf, wenn die Hungeranzeige voll ist. Der Besitzer ist hier langsam: bleib in Bewegung und lauf um ihn herum. Ein Stoß kostet nur etwas Schwanz und ein Futter: die Schlange hält an, dann drückst du eine freie Richtung."),
    ("stage.Kitchen.help", "On greasy tiles the snake cannot turn: it slides straight on until it is off them. Burners flicker before they switch on: never touch a hot one. Walls and your own body are now fatal.", "No piso engordurado a cobra não consegue virar: ela desliza reto até sair dele. As bocas piscam antes de acender: nunca encoste numa quente. Paredes e o próprio corpo agora são fatais.", "En el suelo grasiento la serpiente no puede girar: se desliza recta hasta salir. Los fogones parpadean antes de encenderse: nunca toques uno caliente. Las paredes y tu propio cuerpo ahora son fatales.", "Sul pavimento unto il serpente non può girare: scivola dritto finché non ne esce. I fornelli lampeggiano prima di accendersi: non toccarne mai uno caldo. Muri e il tuo stesso corpo ora sono fatali.", "Auf fettigem Boden kann die Schlange nicht abbiegen: sie rutscht geradeaus, bis sie wieder runter ist. Herdplatten flackern, bevor sie angehen: berühr nie eine heiße. Wände und dein eigener Körper sind jetzt tödlich."),
    ("stage.Backyard.help", "Wet lawn slows everyone down, you and them. Rose bushes always hurt. The dog is fast, but stops to pant now and then: that is your moment.", "A grama molhada deixa todo mundo mais lento, você e eles. Roseiras sempre machucam. O cachorro é rápido, mas para para ofegar de vez em quando: é a sua chance.", "El césped mojado frena a todos, a ti y a ellos. Los rosales siempre hacen daño. El perro es rápido, pero a veces se para a jadear: ese es tu momento.", "Il prato bagnato rallenta tutti, te e loro. Le rose fanno sempre male. Il cane è veloce, ma ogni tanto si ferma ansimando: è il tuo momento.", "Nasser Rasen bremst alle, dich und sie. Rosenbüsche tun immer weh. Der Hund ist schnell, bleibt aber ab und zu hechelnd stehen: das ist deine Chance."),
    ("stage.Street.help", "Cars only hurt your head. If they hit your body, you lose that piece of tail and one food. Wait on the sidewalk for a gap, then cross quickly.", "Carros só machucam a cabeça. Se acertarem o corpo, você perde aquele pedaço da cauda e uma comida. Espere uma brecha na calçada e atravesse rápido.", "Los coches solo hacen daño a la cabeza. Si golpean el cuerpo, pierdes ese trozo de cola y una comida. Espera un hueco en la acera y cruza rápido.", "Le auto fanno male solo alla testa. Se colpiscono il corpo, perdi quel pezzo di coda e un cibo. Aspetta un varco sul marciapiede e attraversa in fretta.", "Autos verletzen nur deinen Kopf. Treffen sie den Körper, verlierst du das Stück Schwanz und ein Futter. Warte auf dem Gehweg auf eine Lücke und überquere schnell."),
    ("stage.Market.help", "Shoppers walk back and forth along the aisles, and bumping into one is a crash. Use the bell to send the owner and the dog away.", "Fregueses andam para lá e para cá nos corredores, e trombar em um é batida. Use o sino para mandar o dono e o cachorro para longe.", "La gente va y viene por los pasillos, y chocar con alguien es un choque. Usa la campana para alejar al dueño y al perro.", "La gente va avanti e indietro tra le corsie, e urtare qualcuno è uno scontro. Usa la campanella per mandare via il padrone e il cane.", "Kunden laufen in den Gängen hin und her, und wer einen anrempelt, crasht. Nutze die Glocke, um Besitzer und Hund wegzulocken."),
    ("stage.Sewer.help", "It is dark: you barely see around your head. The flashlights of the owner and the catcher show where the danger is, and the catcher's net reaches far. Water slows everyone. The ladder is at the top.", "Está escuro: você mal enxerga em volta da cabeça. As lanternas do dono e do agente mostram onde está o perigo, e a rede do agente alcança longe. A água deixa todos lentos. A escada fica lá em cima.", "Está oscuro: apenas ves alrededor de tu cabeza. Las linternas del dueño y del cazador muestran dónde está el peligro, y la red del cazador llega lejos. El agua frena a todos. La escalera está arriba.", "È buio: vedi appena intorno alla testa. Le torce del padrone e dell'accalappiacani mostrano dov'è il pericolo, e la rete arriva lontano. L'acqua rallenta tutti. La scala è in alto.", "Es ist dunkel: du siehst kaum um deinen Kopf. Die Taschenlampen von Besitzer und Tierfänger zeigen, wo die Gefahr ist, und das Netz reicht weit. Wasser bremst alle. Die Leiter ist oben."),

    // Intro pages: the story before each stage.
    ("intro.chapter", "Chapter {0}", "Capítulo {0}", "Capítulo {0}", "Capitolo {0}", "Kapitel {0}"),
    ("intro.start", "Start!", "Começar!", "¡Empezar!", "Via!", "Los!"),
    ("intro.back", "Back", "Voltar", "Volver", "Indietro", "Zurück"),
    ("intro.goal", "Eat {0} to open the exit  ·  Par time {1}  ·  Bonus star: {2} extra food", "Coma {0} para abrir a saída  ·  Tempo-alvo {1}  ·  Estrela bônus: {2} comidas extras", "Come {0} para abrir la salida  ·  Tiempo objetivo {1}  ·  Estrella extra: {2} comidas más", "Mangia {0} per aprire l'uscita  ·  Tempo {1}  ·  Stella bonus: {2} cibi in più", "Friss {0}, um den Ausgang zu öffnen  ·  Zielzeit {1}  ·  Bonusstern: {2} Extrafutter"),
    ("intro.LivingRoom", "Someone left the terrarium lid open. Slinky, a very small snake with a very big appetite, slides out onto the carpet. Socks, cookies, a forgotten sausage... The house is a buffet, and the owner has not noticed. Yet.", "Alguém deixou a tampa do terrário aberta. Slinky, uma cobra bem pequena com um apetite enorme, desliza para o tapete. Meias, biscoitos, uma linguiça esquecida... A casa é um bufê, e o dono ainda não percebeu. Ainda.", "Alguien dejó abierta la tapa del terrario. Slinky, una serpiente muy pequeña con muchísimo apetito, se desliza a la alfombra. Calcetines, galletas, una salchicha olvidada... La casa es un bufé y el dueño no se ha dado cuenta. Todavía.", "Qualcuno ha lasciato aperto il coperchio del terrario. Slinky, un serpente piccolissimo con un appetito enorme, scivola sul tappeto. Calzini, biscotti, una salsiccia dimenticata... La casa è un buffet e il padrone non se n'è accorto. Per ora.", "Jemand hat den Terrariumdeckel offen gelassen. Slinky, eine sehr kleine Schlange mit sehr großem Appetit, gleitet auf den Teppich. Socken, Kekse, eine vergessene Wurst... Das Haus ist ein Buffet, und der Besitzer hat nichts bemerkt. Noch nicht."),
    ("intro.Kitchen", "The smell of breakfast pulls Slinky into the kitchen. Eggs on the counter, fish in the sink, grease on the floor. The owner is awake now, and much less friendly.", "O cheiro do café da manhã puxa Slinky para a cozinha. Ovos no balcão, peixe na pia, gordura no chão. O dono acordou e está bem menos simpático.", "El olor del desayuno arrastra a Slinky a la cocina. Huevos en la encimera, pescado en el fregadero, grasa en el suelo. El dueño ya está despierto y mucho menos simpático.", "Il profumo della colazione trascina Slinky in cucina. Uova sul bancone, pesce nel lavello, unto sul pavimento. Il padrone ora è sveglio, e molto meno simpatico.", "Der Duft vom Frühstück zieht Slinky in die Küche. Eier auf der Arbeitsplatte, Fisch in der Spüle, Fett auf dem Boden. Der Besitzer ist jetzt wach und viel weniger freundlich."),
    ("intro.Backyard", "Through the cat flap and into the sun! The lawn is full of bugs, bones and dropped snacks. Unfortunately, it is also full of dog.", "Pela portinhola do gato e direto para o sol! A grama está cheia de insetos, ossos e petiscos caídos. Infelizmente, também está cheia de cachorro.", "¡Por la gatera y al sol! El césped está lleno de bichos, huesos y bocados caídos. Por desgracia, también está lleno de perro.", "Dalla gattaiola dritto al sole! Il prato è pieno di insetti, ossa e spuntini caduti. Purtroppo è anche pieno di cane.", "Durch die Katzenklappe in die Sonne! Der Rasen ist voller Käfer, Knochen und heruntergefallener Snacks. Leider auch voller Hund."),
    ("intro.Street", "Past the garden gate there is a whole street of open lunch boxes. Between Slinky and the other sidewalk: traffic. Lots of it.", "Depois do portão há uma rua inteira de marmitas abertas. Entre Slinky e a outra calçada: trânsito. Muito trânsito.", "Tras la verja del jardín hay una calle entera de fiambreras abiertas. Entre Slinky y la otra acera: tráfico. Mucho tráfico.", "Oltre il cancello c'è un'intera strada di pranzi al sacco aperti. Tra Slinky e l'altro marciapiede: traffico. Tantissimo.", "Hinter dem Gartentor wartet eine ganze Straße voller offener Brotdosen. Zwischen Slinky und dem anderen Gehweg: Verkehr. Viel Verkehr."),
    ("intro.Market", "Saturday is market day. Fruit, fish and pastries, all at snake height. The owner followed the trail of crumbs, and brought the dog along.", "Sábado é dia de feira. Frutas, peixes e pastéis, tudo na altura de uma cobra. O dono seguiu o rastro de migalhas e trouxe o cachorro junto.", "El sábado hay mercadillo. Fruta, pescado y pasteles, todo a la altura de una serpiente. El dueño siguió el rastro de migas y trajo al perro.", "Il sabato c'è il mercato. Frutta, pesce e paste, tutto ad altezza di serpente. Il padrone ha seguito la scia di briciole e ha portato il cane.", "Samstag ist Markttag. Obst, Fisch und Gebäck, alles auf Schlangenhöhe. Der Besitzer ist der Krümelspur gefolgt und hat den Hund mitgebracht."),
    ("intro.Sewer", "Slinky slipped through a drain and into the dark. Something down here smells delicious. Something down here also has a net.", "Slinky escorregou por um bueiro e caiu no escuro. Alguma coisa aqui embaixo cheira delicioso. Alguma coisa aqui embaixo também tem uma rede.", "Slinky se coló por una alcantarilla y cayó en la oscuridad. Algo aquí abajo huele delicioso. Algo aquí abajo también tiene una red.", "Slinky è scivolato in un tombino, nel buio. Qualcosa quaggiù ha un profumo delizioso. Qualcosa quaggiù ha anche una rete.", "Slinky ist durch einen Gully ins Dunkle gerutscht. Hier unten riecht etwas köstlich. Hier unten hat auch jemand ein Netz."),
    ("outro.LivingRoom", "Out of the living room! The hunger is still there, and the kitchen smells amazing.", "Fora da sala! A fome continua, e a cozinha está com um cheiro incrível.", "¡Fuera de la sala! El hambre sigue ahí y la cocina huele de maravilla.", "Fuori dal soggiorno! La fame è ancora lì, e la cucina ha un profumo fantastico.", "Raus aus dem Wohnzimmer! Der Hunger ist noch da, und die Küche riecht herrlich."),
    ("outro.Kitchen", "Through the back door, well fed and a little greasy.", "Pela porta dos fundos, bem alimentada e um pouco engordurada.", "Por la puerta trasera, bien comida y un poco grasienta.", "Dalla porta sul retro, ben pasciuto e un po' unto.", "Durch die Hintertür, gut genährt und ein bisschen fettig."),
    ("outro.Backyard", "Under the gate and away! The dog will need a nap.", "Por baixo do portão e adeus! O cachorro vai precisar de uma soneca.", "¡Por debajo de la verja y adiós! El perro va a necesitar una siesta.", "Sotto il cancello e via! Il cane avrà bisogno di un pisolino.", "Unter dem Tor durch und weg! Der Hund braucht jetzt ein Nickerchen."),
    ("outro.Street", "Across the street in one piece. Mostly.", "Do outro lado da rua, inteira. Quase.", "Al otro lado de la calle, entera. Más o menos.", "Dall'altra parte della strada, tutto intero. Più o meno.", "Heil über die Straße. Größtenteils."),
    ("outro.Market", "Out of the market with a full belly. The owner bought a bigger terrarium. Just in case.", "Fora da feira de barriga cheia. O dono comprou um terrário maior. Só por precaução.", "Fuera del mercadillo con la barriga llena. El dueño compró un terrario más grande. Por si acaso.", "Fuori dal mercato con la pancia piena. Il padrone ha comprato un terrario più grande. Non si sa mai.", "Mit vollem Bauch raus aus dem Markt. Der Besitzer hat ein größeres Terrarium gekauft. Nur für alle Fälle."),
    ("outro.Sewer", "Up the ladder and into the moonlight. No cage can hold this hunger. Not now, not ever.", "Escada acima, sob a luz da lua. Nenhuma gaiola segura essa fome. Nem agora, nem nunca.", "Escalera arriba y a la luz de la luna. Ninguna jaula detiene este hambre. Ni ahora ni nunca.", "Su per la scala, sotto la luna. Nessuna gabbia ferma questa fame. Né ora, né mai.", "Die Leiter hinauf ins Mondlicht. Kein Käfig hält diesen Hunger auf. Weder jetzt noch jemals."),

    // During an escape.
    ("hud.story", "Story", "História", "Historia", "Storia", "Geschichte"),
    ("hud.quickPlay", "Quick play", "Jogo rápido", "Partida rápida", "Partita veloce", "Schnelles Spiel"),
    ("hud.hunger", "Hunger {0}/{1}", "Fome {0}/{1}", "Hambre {0}/{1}", "Fame {0}/{1}", "Hunger {0}/{1}"),
    ("hud.exitOpen", "Exit open!  Bonus {0}/{1}", "Saída aberta!  Bônus {0}/{1}", "¡Salida abierta!  Extra {0}/{1}", "Uscita aperta!  Bonus {0}/{1}", "Ausgang offen!  Bonus {0}/{1}"),
    ("hud.par", "par {0}", "alvo {0}", "objetivo {0}", "obiettivo {0}", "Ziel {0}"),
    ("escape.go", "GO!", "VAI!", "¡YA!", "VIA!", "LOS!"),
    ("escape.escaped", "ESCAPED!", "FUGIU!", "¡ESCAPÓ!", "FUGGITO!", "ENTKOMMEN!"),
    ("escape.caught", "CAUGHT!", "PEGA!", "¡ATRAPADA!", "PRESO!", "ERWISCHT!"),
    ("escape.crashed", "CRASH!", "BATEU!", "¡CHOQUE!", "SCONTRO!", "AUTSCH!"),
    ("escape.exitOpen", "The exit is open!", "A saída abriu!", "¡La salida está abierta!", "L'uscita è aperta!", "Der Ausgang ist offen!"),
    ("escape.plusFood", "+1", "+1", "+1", "+1", "+1"),
    ("escape.minusFood", "-1", "-1", "-1", "-1", "-1"),
    ("escape.tailCar", "A car ran over your tail!", "Um carro passou na sua cauda!", "¡Un coche te pisó la cola!", "Un'auto ti ha schiacciato la coda!", "Ein Auto hat deinen Schwanz erwischt!"),
    ("escape.tailStepped", "Someone stepped on your tail!", "Pisaram na sua cauda!", "¡Te pisaron la cola!", "Ti hanno pestato la coda!", "Jemand ist auf deinen Schwanz getreten!"),
    ("escape.woke.Owner", "The owner spotted you!", "O dono viu você!", "¡El dueño te vio!", "Il padrone ti ha visto!", "Der Besitzer hat dich entdeckt!"),
    ("escape.woke.Dog", "The dog spotted you!", "O cachorro viu você!", "¡El perro te vio!", "Il cane ti ha visto!", "Der Hund hat dich entdeckt!"),
    ("escape.woke.Catcher", "The catcher spotted you!", "O agente viu você!", "¡El cazador te vio!", "L'accalappiacani ti ha visto!", "Der Tierfänger hat dich entdeckt!"),
    ("escape.woke.many", "They spotted you! Run!", "Eles viram você! Corra!", "¡Te vieron! ¡Corre!", "Ti hanno visto! Scappa!", "Sie haben dich entdeckt! Lauf!"),
    ("escape.alone", "Nobody around. Eat in peace!", "Ninguém por perto. Coma em paz!", "No hay nadie. ¡Come tranquila!", "Nessuno in giro. Mangia in pace!", "Niemand da. Friss in Ruhe!"),
    ("special.Pepper", "Hot pepper", "Pimenta", "Guindilla", "Peperoncino", "Chili"),
    ("special.Ice", "Ice cube", "Gelo", "Hielo", "Ghiaccio", "Eiswürfel"),
    ("special.Shield", "Shield", "Escudo", "Escudo", "Scudo", "Schild"),
    ("special.Bell", "Bell", "Sino", "Campana", "Campanella", "Glocke"),
    ("special.Pepper.eaten", "Hot pepper! Full speed!", "Pimenta! Velocidade máxima!", "¡Guindilla! ¡A toda velocidad!", "Peperoncino! Velocità massima!", "Chili! Volle Fahrt!"),
    ("special.Ice.eaten", "Ice cube! The chasers are frozen.", "Gelo! Os perseguidores congelaram.", "¡Hielo! Los perseguidores se congelan.", "Ghiaccio! Gli inseguitori sono congelati.", "Eiswürfel! Die Verfolger sind eingefroren."),
    ("special.Shield.eaten", "Shield! Crashes and tail cuts do nothing.", "Escudo! Batidas e cortes de cauda não fazem nada.", "¡Escudo! Los choques y los cortes de cola no hacen nada.", "Scudo! Urti e tagli di coda non fanno nulla.", "Schild! Stöße und Schwanzbisse tun nichts."),
    ("special.Pepper.help", "4 s at full speed", "4 s em velocidade máxima", "4 s a toda velocidad", "4 s a tutta velocità", "4 s volle Fahrt"),
    ("special.Ice.help", "Freezes every chaser for 3 s", "Congela os perseguidores por 3 s", "Congela a los perseguidores 3 s", "Congela gli inseguitori per 3 s", "Friert alle Verfolger 3 s ein"),
    ("special.Shield.help", "5 s without crashes or tail cuts", "5 s sem batidas nem cortes de cauda", "5 s sin choques ni cortes de cola", "5 s senza urti né tagli di coda", "5 s ohne Stöße und Schwanzbisse"),
    ("special.Bell.help", "Chasers run to where it rang", "Os perseguidores correm até o sino", "Los perseguidores corren a la campana", "Gli inseguitori corrono alla campanella", "Die Verfolger rennen zur Glocke"),
    ("special.Bell.eaten", "Ding! Everyone runs to the bell.", "Blém! Todos correm para o sino.", "¡Din! Todos corren a la campana.", "Din! Tutti corrono alla campanella.", "Bimm! Alle rennen zur Glocke."),

    // Result screen.
    ("result.food", "Food: {0} of {1}", "Comida: {0} de {1}", "Comida: {0} de {1}", "Cibo: {0} su {1}", "Futter: {0} von {1}"),
    ("result.time", "Time: {0}", "Tempo: {0}", "Tiempo: {0}", "Tempo: {0}", "Zeit: {0}"),
    ("result.length", "Length: {0} segments", "Tamanho: {0} segmentos", "Longitud: {0} segmentos", "Lunghezza: {0} segmenti", "Länge: {0} Glieder"),
    ("result.score", "Score: {0}", "Pontos: {0}", "Puntos: {0}", "Punti: {0}", "Punkte: {0}"),
    ("result.star.escape", "Escape", "Fuga", "Huida", "Fuga", "Flucht"),
    ("result.star.speedy", "Speedy", "Rápida", "Rápida", "Veloce", "Schnell"),
    ("result.star.glutton", "Glutton", "Gulosa", "Glotona", "Golosa", "Vielfraß"),
    ("result.newBest", "New best score!", "Novo recorde!", "¡Nuevo récord!", "Nuovo record!", "Neuer Rekord!"),
    ("result.unlocked", "Unlocked: {0}", "Liberada: {0}", "Desbloqueada: {0}", "Sbloccato: {0}", "Freigeschaltet: {0}"),
    ("result.quickPlayNote", "Quick play earns coins, not stars.", "O jogo rápido dá moedas, não estrelas.", "La partida rápida da monedas, no estrellas.", "La partita veloce dà monete, non stelle.", "Schnelles Spiel gibt Münzen, keine Sterne."),
    ("result.next", "Next: {0}", "Próxima: {0}", "Siguiente: {0}", "Avanti: {0}", "Weiter: {0}"),
    ("result.retry", "Try again", "Tentar de novo", "Reintentar", "Riprova", "Nochmal"),
    ("result.shop", "Shop", "Loja", "Tienda", "Negozio", "Laden"),
    ("result.back", "Back", "Voltar", "Volver", "Indietro", "Zurück"),
    ("result.caught.Owner", "The owner put you back in the terrarium.", "O dono colocou você de volta no terrário.", "El dueño te devolvió al terrario.", "Il padrone ti ha rimesso nel terrario.", "Der Besitzer hat dich zurück ins Terrarium gesetzt."),
    ("result.caught.Dog", "The dog caught you and proudly carried you home.", "O cachorro pegou você e levou para casa, todo orgulhoso.", "El perro te atrapó y te llevó a casa muy orgulloso.", "Il cane ti ha preso e ti ha riportato a casa, tutto fiero.", "Der Hund hat dich geschnappt und stolz nach Hause getragen."),
    ("result.caught.Catcher", "Caught in the net! Straight back home.", "Presa na rede! Direto para casa.", "¡Atrapada en la red! Directa a casa.", "Preso nella rete! Dritto a casa.", "Im Netz gefangen! Ab nach Hause."),
    ("result.crash.Wall", "You slammed into a wall.", "Você bateu de cara na parede.", "Chocaste contra una pared.", "Hai sbattuto contro un muro.", "Du bist gegen eine Wand geknallt."),
    ("result.crash.Hazard", "Ouch! That was hot. Or thorny. Or both.", "Ai! Isso estava quente. Ou espinhoso. Ou os dois.", "¡Ay! Eso quemaba. O pinchaba. O las dos cosas.", "Ahi! Scottava. O pungeva. O tutte e due.", "Autsch! Das war heiß. Oder stachelig. Oder beides."),
    ("result.crash.OwnBody", "You tied yourself in a knot.", "Você deu um nó em si mesma.", "Te hiciste un nudo.", "Ti sei fatto un nodo.", "Du hast dich verknotet."),
    ("result.crash.Car", "Hit by a car. Look both ways next time!", "Atropelada! Olhe para os dois lados da próxima vez!", "¡Te atropelló un coche! Mira a ambos lados la próxima vez.", "Investito da un'auto! La prossima volta guarda bene.", "Vom Auto erwischt! Nächstes Mal nach links und rechts schauen."),
    ("result.crash.Walker", "You bumped into a shopper, who screamed. A lot.", "Você trombou em um freguês, que gritou. Muito.", "Chocaste con alguien que gritó. Mucho.", "Hai urtato un passante, che ha urlato. Tanto.", "Du bist gegen einen Kunden gestoßen, der geschrien hat. Laut."),

    // Quick play.
    ("quick.title", "Quick play", "Jogo rápido", "Partida rápida", "Partita veloce", "Schnelles Spiel"),
    ("quick.stage", "Stage", "Fase", "Fase", "Livello", "Stufe"),
    ("quick.speed", "Snake speed", "Velocidade da cobra", "Velocidad", "Velocità", "Tempo der Schlange"),
    ("quick.chasers", "Chasers", "Perseguidores", "Perseguidores", "Inseguitori", "Verfolger"),
    ("quick.crashes", "Crashes", "Batidas", "Choques", "Urti", "Zusammenstöße"),
    ("quick.foodGoal", "Food goal", "Meta de comida", "Meta de comida", "Obiettivo cibo", "Futterziel"),
    ("quick.specials", "Special items", "Itens especiais", "Objetos especiales", "Oggetti speciali", "Spezialitems"),
    ("quick.start", "Start!", "Começar!", "¡Empezar!", "Via!", "Los!"),
    ("quick.back", "Back", "Voltar", "Volver", "Indietro", "Zurück"),
    ("quick.stage.help", "Only stages opened in the story can be picked.", "Só as fases abertas na história podem ser escolhidas.", "Solo se pueden elegir las fases abiertas en la historia.", "Si possono scegliere solo i livelli aperti nella storia.", "Nur in der Geschichte geöffnete Stufen sind wählbar."),
    ("quick.speed.help", "Slow: 6.4 squares per second. Normal: as in the story. Fast: 9.6 squares per second.", "Lenta: 6,4 casas por segundo. Normal: como na história. Rápida: 9,6 casas por segundo.", "Lenta: 6,4 casillas por segundo. Normal: como en la historia. Rápida: 9,6 casillas por segundo.", "Lenta: 6,4 caselle al secondo. Normale: come nella storia. Veloce: 9,6 caselle al secondo.", "Langsam: 6,4 Felder pro Sekunde. Normal: wie in der Geschichte. Schnell: 9,6 Felder pro Sekunde."),
    ("quick.chasers.help", "Calm: slower and clumsier. Relentless: faster and sharper.", "Calmos: mais lentos e desastrados. Implacáveis: mais rápidos e certeiros.", "Tranquilos: más lentos y torpes. Implacables: más rápidos y certeros.", "Calmi: più lenti e goffi. Implacabili: più veloci e precisi.", "Ruhig: langsamer und tollpatschiger. Gnadenlos: schneller und genauer."),
    ("quick.crashes.help", "As in the story, forgiving (a crash stops the snake and costs some tail) or fatal (any crash ends the escape).", "Como na história, tolerantes (a batida para a cobra e custa cauda) ou fatais (qualquer batida encerra a fuga).", "Como en la historia, indulgentes (el choque para la serpiente y cuesta cola) o fatales (cualquier choque termina la huida).", "Come nella storia, tolleranti (l'urto ferma il serpente e costa coda) o fatali (ogni urto chiude la fuga).", "Wie in der Geschichte, nachsichtig (ein Stoß hält die Schlange an und kostet Schwanz) oder tödlich (jeder Stoß beendet die Flucht)."),
    ("quick.foodGoal.help", "How much the snake must eat before the exit opens.", "Quanto a cobra precisa comer até a saída abrir.", "Cuánto debe comer la serpiente para que se abra la salida.", "Quanto deve mangiare il serpente prima che si apra l'uscita.", "Wie viel die Schlange fressen muss, bis der Ausgang aufgeht."),
    ("quick.specials.help", "Hot pepper, ice cube, shield and bell.", "Pimenta, gelo, escudo e sino.", "Guindilla, hielo, escudo y campana.", "Peperoncino, ghiaccio, scudo e campanella.", "Chili, Eiswürfel, Schild und Glocke."),
    ("quick.start.help", "Quick play earns coins but no stars.", "O jogo rápido dá moedas, mas não estrelas.", "La partida rápida da monedas, pero no estrellas.", "La partita veloce dà monete ma non stelle.", "Schnelles Spiel gibt Münzen, aber keine Sterne."),
    ("quick.back.help", "Your choices are saved.", "Suas escolhas ficam salvas.", "Tus elecciones se guardan.", "Le tue scelte vengono salvate.", "Deine Auswahl wird gespeichert."),
    ("speed.Slow", "Slow", "Lenta", "Lenta", "Lenta", "Langsam"),
    ("speed.Normal", "Normal", "Normal", "Normal", "Normale", "Normal"),
    ("speed.Fast", "Fast", "Rápida", "Rápida", "Veloce", "Schnell"),
    ("chasers.Calm", "Calm", "Calmos", "Tranquilos", "Calmi", "Ruhig"),
    ("chasers.Normal", "Normal", "Normais", "Normales", "Normali", "Normal"),
    ("chasers.Relentless", "Relentless", "Implacáveis", "Implacables", "Implacabili", "Gnadenlos"),
    ("crashes.Stage", "As in the story", "Como na história", "Como en la historia", "Come nella storia", "Wie in der Geschichte"),
    ("crashes.Forgiving", "Forgiving", "Tolerantes", "Indulgentes", "Tolleranti", "Nachsichtig"),
    ("crashes.Fatal", "Fatal", "Fatais", "Fatales", "Fatali", "Tödlich"),

    // Shop.
    ("shop.title", "Shop", "Loja", "Tienda", "Negozio", "Laden"),
    ("shop.shelf", "Shelf", "Prateleira", "Estante", "Scaffale", "Regal"),
    ("shop.wearing", "Wearing", "Usando", "Puesto", "Indossato", "Angezogen"),
    ("shop.owned", "Owned", "Comprado", "Comprado", "Posseduto", "Gekauft"),
    ("shop.price", "{0} coins", "{0} moedas", "{0} monedas", "{0} monete", "{0} Münzen"),
    ("shop.bought", "Bought: {0}", "Comprado: {0}", "Comprado: {0}", "Acquistato: {0}", "Gekauft: {0}"),
    ("shop.missing", "{0} coins short", "Faltam {0} moedas", "Faltan {0} monedas", "Mancano {0} monete", "Es fehlen {0} Münzen"),
    ("shop.progress", "{0}/{1} items  ·  {2} coins earned", "{0}/{1} itens  ·  {2} moedas ganhas", "{0}/{1} objetos  ·  {2} monedas ganadas", "{0}/{1} oggetti  ·  {2} monete guadagnate", "{0}/{1} Items  ·  {2} Münzen verdient"),
    ("shop.hint", "Cosmetics only: they never change the rules.", "Só visual: nunca muda as regras.", "Solo estética: nunca cambia las reglas.", "Solo estetica: non cambia mai le regole.", "Nur Optik: ändert nie die Regeln."),
    ("shop.back", "Back", "Voltar", "Volver", "Indietro", "Zurück"),
    ("shelf.Skin", "Skin", "Pele", "Piel", "Pelle", "Haut"),
    ("shelf.Pattern", "Pattern", "Estampa", "Dibujo", "Motivo", "Muster"),
    ("shelf.Hat", "Hats", "Chapéus", "Sombreros", "Cappelli", "Hüte"),
    ("shelf.Eyes", "Eyes", "Olhos", "Ojos", "Occhi", "Augen"),
    ("shelf.Trail", "Trail", "Rastro", "Estela", "Scia", "Spur"),
    ("item.Skin.Emerald", "Emerald", "Esmeralda", "Esmeralda", "Smeraldo", "Smaragd"),
    ("item.Skin.Coral", "Coral", "Coral", "Coral", "Corallo", "Koralle"),
    ("item.Skin.Banana", "Banana", "Banana", "Plátano", "Banana", "Banane"),
    ("item.Skin.Ocean", "Ocean", "Oceano", "Océano", "Oceano", "Ozean"),
    ("item.Skin.Grape", "Grape", "Uva", "Uva", "Uva", "Traube"),
    ("item.Skin.Albino", "Albino", "Albina", "Albina", "Albino", "Albino"),
    ("item.Skin.Midnight", "Midnight", "Meia-noite", "Medianoche", "Mezzanotte", "Mitternacht"),
    ("item.Skin.Rainbow", "Rainbow", "Arco-íris", "Arcoíris", "Arcobaleno", "Regenbogen"),
    ("item.Skin.Gold", "Gold", "Ouro", "Oro", "Oro", "Gold"),
    ("item.Pattern.Plain", "Plain", "Lisa", "Liso", "Tinta unita", "Schlicht"),
    ("item.Pattern.Stripes", "Stripes", "Listras", "Rayas", "Strisce", "Streifen"),
    ("item.Pattern.Spots", "Spots", "Bolinhas", "Lunares", "Pois", "Punkte"),
    ("item.Pattern.Diamonds", "Diamonds", "Losangos", "Rombos", "Rombi", "Rauten"),
    ("item.Pattern.Rings", "Rings", "Anéis", "Anillos", "Anelli", "Ringe"),
    ("item.Pattern.Zigzag", "Zigzag", "Zigue-zague", "Zigzag", "Zigzag", "Zickzack"),
    ("item.Hat.None", "No hat", "Sem chapéu", "Sin sombrero", "Senza cappello", "Kein Hut"),
    ("item.Hat.Cap", "Cap", "Boné", "Gorra", "Berretto", "Kappe"),
    ("item.Hat.Beanie", "Beanie", "Gorro", "Gorro de lana", "Berretta di lana", "Mütze"),
    ("item.Hat.PartyHat", "Party hat", "Chapéu de festa", "Gorro de fiesta", "Cappellino da festa", "Partyhut"),
    ("item.Hat.TopHat", "Top hat", "Cartola", "Chistera", "Cilindro", "Zylinder"),
    ("item.Hat.Bow", "Bow", "Laço", "Lazo", "Fiocco", "Schleife"),
    ("item.Hat.Crown", "Crown", "Coroa", "Corona", "Corona", "Krone"),
    ("item.Eyes.Normal", "Normal eyes", "Olhos normais", "Ojos normales", "Occhi normali", "Normale Augen"),
    ("item.Eyes.Sleepy", "Sleepy", "Sonolentos", "Dormilones", "Assonnati", "Verschlafen"),
    ("item.Eyes.Sunglasses", "Sunglasses", "Óculos escuros", "Gafas de sol", "Occhiali da sole", "Sonnenbrille"),
    ("item.Eyes.Googly", "Googly eyes", "Olhos esbugalhados", "Ojos saltones", "Occhi ballerini", "Wackelaugen"),
    ("item.Eyes.Hearts", "Heart eyes", "Olhos de coração", "Ojos de corazón", "Occhi a cuore", "Herzaugen"),
    ("item.Eyes.Lashes", "Lashes", "Cílios", "Pestañas", "Ciglia", "Wimpern"),
    ("item.Trail.None", "No trail", "Sem rastro", "Sin estela", "Nessuna scia", "Keine Spur"),
    ("item.Trail.Bubbles", "Bubbles", "Bolhas", "Burbujas", "Bolle", "Blasen"),
    ("item.Trail.Sparkles", "Sparkles", "Brilhos", "Destellos", "Scintille", "Funkeln"),
    ("item.Trail.Hearts", "Hearts", "Corações", "Corazones", "Cuori", "Herzen"),
    ("item.Trail.Crumbs", "Crumbs", "Migalhas", "Migas", "Briciole", "Krümel"),
};

var root = args.Length > 0 ? args[0] : Directory.GetCurrentDirectory();
var folder = Path.Combine(root, "src", "SlinkyEscape", "Content", "Lang");
Directory.CreateDirectory(folder);

var seen = new HashSet<string>();
foreach (var entry in texts)
{
    if (!seen.Add(entry.Key))
    {
        throw new InvalidOperationException($"Duplicate key: {entry.Key}");
    }
}

// Keep accents readable in the files instead of \u00e9 escapes.
var options = new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
for (var language = 0; language < codes.Length; language++)
{
    var table = new Dictionary<string, string>();
    foreach (var entry in texts)
    {
        table[entry.Key] = language switch
        {
            0 => entry.En,
            1 => entry.Pt,
            2 => entry.Es,
            3 => entry.It,
            _ => entry.De,
        };
    }

    var path = Path.Combine(folder, $"{codes[language]}.json");
    File.WriteAllText(path, JsonSerializer.Serialize(table, options) + "\n");
    Console.WriteLine($"{path}: {table.Count} texts");
}
