"""ANDES-SIM Practical & Cultured Male Narration Generator (Edge Neural TTS, Native 24 kHz).

Generates all 76 click-triggered Spanish voiceovers using `es-MX-JorgeNeural`
at natural cadence (`rate="+0%"`, no pitch warping) and native 24 kHz 16-bit PCM.
Every script translates technical cybersecurity terms into clear, practical
cause-and-effect language (what it is, what it does, how it helps, and what it prevents).
"""

import asyncio
import glob
import os
import wave

import av
import edge_tts
import numpy as np

VOICE_NAME = "es-MX-JorgeNeural"
VOICE_RATE = "+0%"
OUTPUT_DIR = os.path.join("Assets", "_AndesSim", "Resources", "Audio", "Narration")

NARRATION_SCRIPTS = {
    # --- Menú Inicial y Fases ---
    "Voice_01_Bienvenida": (
        "Bienvenido a Andes Sim, el simulador de ciberseguridad del Banco Andino, "
        "basado en el caso real del intento de robo bancario del grupo Lazarus. "
        "En este menú decides cómo quieres vivir la experiencia: en Modo Ataque verás paso a paso cómo un correo trampa logra robar ochenta y un millones de dólares; "
        "en Modo Defensa verás cómo cada herramienta de seguridad corta el paso del virus y evita cualquier pérdida. "
        "Nada se activa solo al mirar: haz clic o toca cada botón cuando quieras activarlo y escuchar exactamente qué hace."
    ),
    "Voice_02_ModoAtaqueElegido": (
        "Has elegido el Modo Ataque. Este modo prepara la oficina sin defensas para que comprendas cómo ocurre un robo bancario por dentro. "
        "Primero entrarás a la computadora uno para revisar el correo trampa y la clave anotada en papel; "
        "después pasarás a la computadora dos para ver cómo el virus cruza la red hacia los pagos Swift; "
        "y terminarás en la computadora tres leyendo los registros del ataque. Cuando quieras empezar, pulsa Iniciar Simulación."
    ),
    "Voice_03_ModoDefensaElegido": (
        "Has elegido el Modo Defensa. Este modo activa todas las barreras del banco para enseñarte en la práctica para qué sirve cada protección. "
        "En la computadora uno verás cómo el sándbox y el aviso al equipo de seguridad eliminan el archivo peligroso antes de abrirlo; "
        "en la computadora dos comprobarás cómo la red V L A N corta el paso hacia Swift y el token físico bloquea robos con clave copiada; "
        "y en la computadora tres verás al firewall cerrar la conexión del atacante. Pulsa Iniciar Simulación para comenzar."
    ),
    "Voice_04_GuiaPasosMenu": (
        "Has abierto la Guía Rápida. Esta pantalla te muestra los cuatro pasos del recorrido para que siempre sepas qué sigue: "
        "primero, revisar el correo y marcar las tres pistas de engaño en la computadora uno; "
        "segundo, examinar la contraseña escrita en papel y los registros de red; "
        "tercero, comparar el Modo Ataque contra el Modo Defensa; "
        "y cuarto, ir al tablero de sospechosos para decidir quién tuvo responsabilidad. Esto te ayuda a avanzar con orden y sin perderte."
    ),
    "Voice_05_InicioOficina": (
        "Ya estás dentro de la oficina de pagos del Banco Andino. "
        "En este momento acaba de llegar un correo sospechoso a la computadora uno de Carla Mendoza. "
        "Haz clic en los monitores o en los aros verdes del piso para moverte, y mira en la barra inferior las tres fases completadas. "
        "Cuando pulses cualquier botón o equipo, te explicaré exactamente qué hace y qué problema ayuda a evitar."
    ),

    # --- Botones y Pestañas del Menú ---
    "Voice_Btn_IniciarSim": (
        "Has pulsado Iniciar Simulación. Este botón cierra el menú principal, enciende el reloj de evaluación de tres minutos "
        "y te lleva directamente frente a la computadora uno con el modo que escogiste. "
        "Así puedes comenzar tu recorrido guiado de forma ordenada y sin distracciones."
    ),
    "Voice_Hover_ModoAtaque": (
        "Este botón activa el Modo Ataque. Sirve para poner la oficina sin medidas de protección "
        "y ver paso a paso cómo un simple correo engañoso termina provocando el robo de ochenta y un millones de dólares. "
        "Esto te ayuda a entender qué sale mal cuando un banco descuida su seguridad."
    ),
    "Voice_Hover_ModoDefensa": (
        "Este botón activa el Modo Defensa. Sirve para encender todas las protecciones del banco —sándbox, aviso al S O C, red V L A N, token físico y firewall— "
        "para que veas en vivo cómo cada una corta una parte del ataque y evita que se pierda un solo dólar."
    ),
    "Voice_Btn_CreditosEtica": (
        "Has abierto Créditos y Ética. Esta ventana presenta a los integrantes del Equipo Uno, los recursos empleados "
        "y las leyes peruanas que guían este trabajo: la Ley treinta mil noventa y seis contra delitos informáticos y la Ley veintinueve mil setecientos treinta y tres de protección de datos personales. "
        "Al abrirse oculta lo que hay detrás para que leas limpio y te recuerda que todo lo aprendido aquí es únicamente para proteger sistemas y prevenir fraudes."
    ),
    "Voice_Btn_CerrarCreditos": (
        "Has cerrado la ventana de Créditos y Ética. Esto oculta el panel informativo y te devuelve exactamente a la pantalla anterior "
        "sin que se mezclen ventanas, para que continúes tu recorrido con comodidad."
    ),
    "Voice_Btn_MenuTab_Inicio": (
        "Has entrado a la pestaña Inicio. Aquí puedes elegir entre Modo Ataque o Modo Defensa, "
        "comprobar cuántas de las tres fases llevas completas y pulsar Iniciar Simulación. "
        "Es tu punto central para decidir qué experiencia quieres probar."
    ),
    "Voice_Btn_MenuTab_Mapa": (
        "Has abierto la pestaña Mapa. Aquí tienes botones directos para ir a la computadora uno de correo, "
        "la computadora dos de transferencias Swift, la computadora tres de registros S I E M o al tablero de sospechosos. "
        "Esto te ayuda a ubicarte rápido en la oficina y saltar al puesto que necesites revisar."
    ),
    "Voice_Btn_MenuTab_Sospechosos": (
        "Has abierto la pestaña Sospechosos. Aquí puedes ver por adelantado a las cuatro personas relacionadas con el incidente: "
        "Samuel Torres, Hugo Benavides, Carla Mendoza y Renzo Aliaga. "
        "Pulsa sobre cada nombre para conocer su papel y llegar bien preparado a tu decisión final."
    ),
    "Voice_Btn_MenuTab_Guia": (
        "Has abierto la pestaña Guía. Aquí se explica cómo girar la vista en trescientos sesenta grados, "
        "cómo seleccionar todo únicamente haciendo clic o tocando la pantalla y cuál es el orden recomendado del caso. "
        "Esto te ayuda a manejar el simulador con soltura desde el primer minuto."
    ),
    "Voice_Btn_MenuTab_Ajustes": (
        "Has abierto la pestaña Ajustes. Desde aquí puedes cambiar la luz de la oficina, silenciar o activar el audio, "
        "probar esta voz guía y lanzar una vista panorámica del virus en tres dimensiones. "
        "Sirve para dejar la imagen y el sonido exactamente a tu gusto."
    ),
    "Voice_Hover_QuickTp_PC1": (
        "Te diriges a la computadora uno, el puesto de Carla Mendoza. "
        "Aquí llega el correo fraudulento y está pegada la nota con su contraseña. "
        "Revisar este puesto te ayuda a entender cómo empieza el engaño y cómo frenarlo antes de que entre un virus."
    ),
    "Voice_Hover_QuickTp_PC2": (
        "Te diriges a la computadora dos, la terminal bancaria Swift donde se envían transferencias internacionales de dinero. "
        "Aquí verás cómo la falta de separación de red permite el robo en Modo Ataque, "
        "y cómo la red V L A N junto al token físico lo detienen por completo en Modo Defensa."
    ),
    "Voice_Hover_QuickTp_PC3": (
        "Te diriges a la computadora tres, la consola S I E M de vigilancia del banco. "
        "Aquí se muestran las horas exactas del incidente, la dirección del atacante y el bloqueo del firewall. "
        "Esta estación te ayuda a reunir las pruebas técnicas de cómo ocurrió o cómo se detuvo el ataque."
    ),
    "Voice_Hover_QuickTp_Tablero": (
        "Te diriges al Tablero de Sospechosos. Allí podrás leer lo que hay a favor y en contra de cada trabajador "
        "y marcar quién consideras responsable, cerrando el caso con argumentos reales."
    ),
    "Voice_Btn_AudioToggle": (
        "Has pulsado el botón de Audio. Este interruptor enciende o apaga el sonido general, los efectos y esta voz guía. "
        "Te ayuda a activar la narración cuando quieras explicaciones o silenciarla si estás en un lugar tranquilo."
    ),
    "Voice_Btn_TestVoice": (
        "Has pulsado Probar Voz. Este botón reproduce una muestra del narrador y baja suavemente la música de fondo "
        "para que compruebes que escuchas todo claro, nítido y a buen volumen antes de entrar a la oficina."
    ),
    "Voice_Btn_Iluminacion": (
        "Has cambiado la iluminación de la oficina. Este botón alterna entre Oficina Clara, S O C Cian Neón y Ciber Nocturno "
        "para que elijas el brillo y contraste que resulte más cómodo para tus ojos mientras lees las pantallas."
    ),
    "Voice_Btn_DemoVirus": (
        "Has iniciado la Demostración del Virus en tres dimensiones. La cámara se coloca brevemente en el centro de la sala "
        "para que veas cómo un virus salta de una computadora a otra cuando no hay barreras que corten la red, y luego te regresa al menú."
    ),

    # --- PC 1: Correo, Pistas y Post-It ---
    "Voice_06_CorreoParte1": (
        "Estás en la computadora uno, pestaña uno: Leer Correo. "
        "Carla Mendoza acaba de recibir un supuesto currículum urgente para el área de pagos. "
        "Aquí puedes leer quién lo envía, el asunto con tono de apuro y el archivo adjunto sospechoso. "
        "Revísalo con calma y pulsa el botón Siguiente para pasar a marcar las tres pistas que demuestran que es una estafa."
    ),
    "Voice_07_CorreoParte2": (
        "Estás en la pestaña dos: Marcar las tres pistas del fraude. "
        "Aquí tienes tres botones que representan las señales clave del engaño: el dominio falso, la urgencia artificial y el archivo punto S C R. "
        "Pulsa cada uno para registrar la prueba y escuchar cómo evitar caer en esa trampa. "
        "Luego podrás pulsar Simular Ataque o Modo Defensa para ver las consecuencias."
    ),
    "Voice_Clue_DominioFalso": (
        "Has marcado la pista uno: Dominio Falso. La dirección del remitente termina en un sitio externo que no está verificado por controles de correo auténtico. "
        "Revisar siempre el dominio real después de la arroba te ayuda a descubrir impostores y evita que abras correos que fingen ser de postulantes o jefes del banco."
    ),
    "Voice_Clue_Urgencia": (
        "Has marcado la pista dos: Urgencia Artificial. El mensaje insiste en que es urgente para poner nerviosa a la persona y hacerla actuar rápido sin preguntar. "
        "Reconocer esta presión te ayuda a detenerte un segundo, confirmar el mensaje por otro medio y evitar errores por apuro."
    ),
    "Voice_Clue_ArchivoScr": (
        "Has marcado la pista tres: Archivo punto S C R. Aunque dice ser un currículum, un archivo terminado en punto S C R en realidad es un programa ejecutable de Windows escondido dentro de un comprimido. "
        "Revisar la extensión real del archivo te ayuda a detectar programas disfrazados y evita que instales un virus al hacer doble clic."
    ),
    "Voice_08_SenalDetectada": (
        "Pista registrada correctamente en tu expediente. Pulsa las señales que faltan para terminar de revisar el correo."
    ),
    "Voice_09_TresSenalesCompletas": (
        "Muy bien: has marcado las tres de tres señales del fraude y guardaste la evidencia del correo. "
        "Con esto comprobado, ahora puedes pulsar Ver Post-it de claves para revisar el papel junto al monitor, "
        "pulsar Simular Ataque para ver el daño en la red, o pulsar Modo Defensa para ver cómo las barreras lo frenan."
    ),
    "Voice_10_AtaqueDetonado": (
        "Has detonado la simulación de ataque en la computadora uno. Al abrir el archivo falso, se instala un virus escondido "
        "llamado s v c host de actualización que espía el equipo y copia la contraseña escrita en el Post-it de Carla. "
        "Como no hay nada que corte la red entre oficinas, el virus queda listo para cruzar hacia la computadora dos. "
        "Cuando termine la barra, pulsa Continuar a la computadora dos para ver qué ocurre en Swift."
    ),
    "Voice_13_PostItEvidencia": (
        "Has abierto la evidencia del Post-it físico. Es la nota amarilla pegada al borde del monitor de Carla con su usuario, contraseña y clave de Swift a la vista de cualquiera. "
        "Esta prueba te enseña por qué nunca se deben escribir contraseñas en papel ni depender de una sola clave fija: "
        "proteger tus credenciales y exigir un segundo código físico evita que alguien use tu cuenta para mover dinero."
    ),

    # --- PC 2: SWIFT (Modo Ataque) ---
    "Voice_14_TerminalSwift": (
        "Estás en la fase dos: la computadora dos, terminal financiera Swift. "
        "Swift es la red que usan los bancos para enviarse grandes sumas de dinero entre países mediante órdenes llamadas M T ciento tres. "
        "En la tabla de arriba ves dos envíos normales y una tercera orden falsa metida por el virus por ochenta y un millones de dólares rumbo a Filipinas. "
        "Pulsa cada uno de los tres botones inferiores para descubrir qué falló aquí y cómo se habría evitado."
    ),
    "Voice_Swift_Fail1_Destino": (
        "Has marcado la falla uno: Destino Anómalo. El virus ordenó enviar ochenta y un millones de dólares a un banco en Manila, Filipinas, "
        "un monto y destino completamente fuera de lo normal para el Banco Andino. "
        "Tener alertas automáticas de montos y destinos inusuales ayuda a congelar la operación al instante y evita que el dinero salga del país."
    ),
    "Voice_Swift_Fail2_RedPlana": (
        "Has marcado la falla dos: Red Plana sin separación V L A N. Como todas las computadoras del banco estaban unidas en la misma red sin ningún corte, "
        "el virus que entró por el correo común en la computadora uno pudo cruzar libremente hasta la computadora de dinero Swift. "
        "Usar una red V L A N sirve justamente para cortar esa conexión entre áreas y evitar que un contagio en correos llegue jamás a los pagos bancarios."
    ),
    "Voice_Swift_Fail3_SinMfa": (
        "Has marcado la falla tres: Sin Token M F A. Esta terminal solo pidió la contraseña fija que estaba anotada en el papel de Carla, sin solicitar un código físico temporal. "
        "Exigir un token M F A ayuda a confirmar que la operadora real está presente y evita que una clave robada sirva para autorizar transferencias."
    ),
    "Voice_Swift_EjecutarGiro": (
        "Has pulsado Ejecutar Giro y Pasar a la computadora tres. Ahora observas cómo se envía la transferencia ilegal de ochenta y un millones de dólares "
        "y enseguida pasarás a la computadora tres para ver las huellas que quedaron grabadas en los registros de seguridad S I E M."
    ),

    # --- PC 3: SIEM y Resumen de Ataque ---
    "Voice_15_ConsolaSiem": (
        "Estás en la fase tres del Modo Ataque: la computadora tres, consola S I E M de seguridad. "
        "El S I E M es el tablero central que guarda con hora exacta todo lo que pasó en las computadoras y en la red del banco: "
        "a las nueve y catorce entró el virus, a las nueve y dieciocho se envió el dinero y a las nueve y veintiuno se abrió la salida hacia los atacantes. "
        "Pulsa los tres botones inferiores para entender qué significa cada huella."
    ),
    "Voice_Siem_Ind1_IpC2": (
        "Has marcado el indicador uno: Dirección I P del atacante. Es la dirección externa ciento ochenta y cinco, punto ciento treinta, punto cuarenta y cuatro, punto ochenta y dos, "
        "desde donde los delincuentes controlan las computadoras infectadas a distancia. "
        "Identificar esta dirección ayuda al equipo de seguridad a bloquearla en el firewall y así cortar el control remoto del atacante."
    ),
    "Voice_Siem_Ind2_Svchost": (
        "Has marcado el indicador dos: Proceso falso inyectado. El virus se puso el nombre s v c host de actualización para parecerse a un programa normal de Windows y pasar sin levantar sospechas. "
        "Vigilar los procesos activos en el S I E M ayuda a descubrir programas disfrazados y evita que sigan robando claves en silencio."
    ),
    "Voice_Siem_Ind3_Ssl443": (
        "Has marcado el indicador tres: Salida disfrazada por puerto cuatrocientos cuarenta y tres. "
        "El virus aprovecha el mismo puerto cifrado que usan las páginas web seguras para esconder la fuga de datos y burlar controles simples. "
        "Supervisar estas salidas ayuda a descubrir robos ocultos y evita que saquen información confidencial del banco."
    ),
    "Voice_11_RoboConsumado": (
        "Has llegado al resumen completo del Modo Ataque tras terminar las tres fases. "
        "Aquí ves unida toda la cadena: el correo engañoso en la computadora uno, el salto sin corte de red hasta Swift en la computadora dos "
        "y la fuga hacia el atacante en la computadora tres. "
        "Ahora pulsa Ver Modo Defensa para comprobar cómo cada herramienta corta este ataque y protege el banco."
    ),

    # --- Modo Defensa (PC 1, PC 2, PC 3) ---
    "Voice_12_CuarentenaSandbox": (
        "Has activado la cuarentena en sándbox. El archivo sospechoso del correo se envía de inmediato a una computadora virtual cerrada aparte de la red del banco. "
        "Esto ayuda a probar el archivo sin riesgo y evita que el virus toque o infecte los equipos reales de la oficina."
    ),
    "Voice_Def_PC1_Intro": (
        "Estás en la fase uno del Modo Defensa, en la computadora uno. "
        "Aquí verás cómo detener el ataque desde el primer segundo, antes de que nadie abra el correo trampa. "
        "Pulsa los tres botones de control de abajo para entender cómo trabaja el sándbox, el aviso al S O C y por qué el equipo queda limpio."
    ),
    "Voice_Def_PC1_Chk1_Sandbox": (
        "Has verificado el control uno: Sándbox o caja de arena. El sándbox abre el archivo sospechoso dentro de una máquina virtual aislada, totalmente separada de la red del banco. "
        "Eso ayuda a descubrir que el supuesto currículum es en realidad un virus y destruirlo ahí mismo, evitando que infecte la computadora de Carla."
    ),
    "Voice_Def_PC1_Chk2_ReporteSoc": (
        "Has verificado el control dos: Reporte al S O C. El S O C es el centro de vigilancia de seguridad del banco. "
        "Avisarles al anexo cuatro mil cuarenta ayuda a borrar ese mismo correo trampa de las dieciséis computadoras de la oficina en segundos, "
        "evitando que otro compañero caiga en el engaño."
    ),
    "Voice_Def_PC1_Chk3_SinEjecucion": (
        "Has verificado el control tres: Computadora uno limpia. Como el archivo peligroso fue interceptado y bloqueado antes de abrirse, "
        "el virus nunca se instaló en el sistema. Esto evita el robo de contraseñas y corta el problema desde la raíz."
    ),
    "Voice_Def_PC2_Intro": (
        "Estás en la fase dos del Modo Defensa, en la computadora dos de pagos Swift. "
        "Aquí comprobarás las barreras que protegen el dinero incluso si alguien intentara usar una clave robada. "
        "Pulsa los tres controles inferiores para entender cómo actúan el token M F A, la red V L A N y el bloqueo automático del envío."
    ),
    "Voice_Def_PC2_Chk1_Mfa": (
        "Has verificado el control uno: Token físico M F A. Es un dispositivo de bolsillo que genera un código nuevo de seis números cada treinta segundos. "
        "Esto ayuda a comprobar que la persona autorizada está físicamente ahí y evita que un ladrón use una contraseña copiada del papel para sacar dinero."
    ),
    "Voice_Def_PC2_Chk2_Vlan": (
        "Has verificado el control dos: Red segmentada V L A N. La red V L A N sirve para dividir y cortar la conexión directa "
        "entre las computadoras comunes de correo y la terminal crítica de pagos Swift. "
        "Eso ayuda a encerrar cualquier amenaza en una zona aislada y evita que un virus salte hacia donde se transfieren millones de dólares."
    ),
    "Voice_Def_PC2_Chk3_GiroBloqueado": (
        "Has verificado el control tres: Giro fraudulento bloqueado. Gracias al corte de red y al requisito del token físico, "
        "el intento de enviar ochenta y un millones de dólares fue rechazado en milisegundos, evitando cualquier pérdida para el Banco Andino."
    ),
    "Voice_Def_PC3_Intro": (
        "Estás en la fase tres del Modo Defensa, en la computadora tres de monitoreo S I E M y firewall. "
        "Aquí el equipo de seguridad cierra el paso hacia internet y confirma que todo quedó protegido. "
        "Pulsa los tres controles inferiores para conocer qué hace el firewall, cómo ayuda el S I E M y cerrar la defensa exitosa."
    ),
    "Voice_Def_PC3_Chk1_Firewall": (
        "Has verificado el control uno: Firewall perimetral. El firewall funciona como una muralla cerrada en la frontera de internet del banco. "
        "Sirve para cortar de golpe toda conexión hacia la dirección atacante ciento ochenta y cinco, punto ciento treinta, punto cuarenta y cuatro, punto ochenta y dos, "
        "evitando que los delincuentes controlen equipos desde afuera o saquen datos robados."
    ),
    "Voice_Def_PC3_Chk2_AlertaSiem": (
        "Has verificado el control dos: Alerta unificada en el S I E M. El S I E M reúne en una sola pantalla los avisos del correo, la red V L A N y el firewall al instante. "
        "Esto ayuda al equipo de seguridad a ver el panorama completo en segundos y evita que alguna pista del ataque pase sin atención."
    ),
    "Voice_Def_PC3_Chk3_AuditoriaOk": (
        "Has verificado el control tres: Auditoría final aprobada. Todas las defensas funcionaron en equipo: cero computadoras infectadas y cero dólares perdidos. "
        "Ahora puedes pulsar Ir a Pizarra de Sospechosos o pulsar Completar Defensa Exitosa para cerrar esta práctica."
    ),
    "Voice_16_DefensaActivada": (
        "Has activado una nueva barrera defensiva. Queda marcada en tu avance para mostrar cómo cada control reduce el riesgo del banco."
    ),
    "Voice_17_TodasDefensasActivas": (
        "Has activado las tres defensas principales: sándbox, aviso al equipo S O C y token físico M F A. "
        "Con estas barreras juntas se corta el paso del virus y se evita cualquier robo en el Banco Andino."
    ),
    "Voice_18_ConsolaDefensaZona": (
        "Estás frente a la consola de vigilancia del S O C. Desde esta zona se supervisan las alertas del banco y las barreras que bloquean conexiones peligrosas."
    ),

    # --- Tablero de Sospechosos y Cierre ---
    "Voice_19_TableroSospechosos": (
        "Estás frente al Tablero de Sospechosos. Aquí reúnes todo lo que viste en las tres computadoras para sacar tu propia conclusión. "
        "Pulsa sobre el nombre de cada trabajador a la izquierda para escuchar qué pistas hay en su contra y a su favor, "
        "y cuando decidas quién tiene la mayor responsabilidad, pulsa el botón verde Elegir Responsable."
    ),
    "Voice_Suspect_SamuelTorres": (
        "Has seleccionado la ficha del ingeniero Samuel Torres, encargado de Seguridad Informática. "
        "A su favor, pidió tres veces comprar un sistema sándbox para revisar archivos peligrosos. "
        "En su contra, no terminó de configurar la red V L A N que debía cortar el paso entre las computadoras de correo y Swift. "
        "Considera cuánto pesó esa falla técnica al tomar tu decisión."
    ),
    "Voice_Suspect_HugoBenavides": (
        "Has seleccionado la ficha del licenciado Hugo Benavides, jefe de Operaciones. "
        "En su contra, priorizó la rapidez del trabajo diario sobre la seguridad, pidiendo retirar filtros y postergar controles por ahorro de presupuesto. "
        "Evalúa cómo una decisión administrativa permisiva puede dejar al banco desprotegido."
    ),
    "Voice_Suspect_CarlaMendoza": (
        "Has seleccionado la ficha de Carla Mendoza, operadora de transferencias en la computadora uno. "
        "En su contra, dejó su contraseña escrita en un Post-it a la vista y casi abre el archivo trampa. "
        "A su favor, sufrió presión psicológica de un correo engañoso sin contar con capacitación continua ni un token físico obligatorio."
    ),
    "Voice_Suspect_RenzoAliaga": (
        "Has seleccionado la ficha de Renzo Aliaga, técnico de soporte externo. "
        "En su contra, estuvo moviendo cables debajo de la computadora uno, pudo ver directamente el Post-it con las claves "
        "y entró a la oficina de noche sin supervisión. Compara estas pruebas de acceso físico con el resto del personal."
    ),
    "Voice_Suspect_HipotesisGuardada": (
        "Has pulsado Elegir Responsable. Tu decisión quedó registrada oficialmente en el expediente del caso Banco Andino, "
        "cerrando tu análisis forense con base en las pruebas que recolectaste."
    ),
    "Voice_20_FinalAtaque": (
        "Has completado el Modo Ataque. Este resultado muestra el costo de trabajar sin barreras: "
        "tres computadoras infectadas, ochenta y un millones de dólares robados y un riesgo total cercano a novecientos cincuenta y un millones. "
        "Pulsa Probar Modo Defensa para ver de inmediato cómo cortar la red y aplicar controles evita este desastre."
    ),
    "Voice_21_FinalDefensa": (
        "Has completado el Modo Defensa con éxito. Gracias al sándbox, el aviso al equipo de seguridad, la red V L A N que cortó el salto a Swift, "
        "el token físico y el firewall, se logró cero equipos infectados y cero dólares perdidos. "
        "Ahora puedes pulsar Ver Sospechosos, revisar Créditos y Ética o regresar al Menú Inicial."
    ),
    "Voice_Hover_ProbarDefensa": (
        "Has pulsado Probar Modo Defensa. Este botón reinicia la oficina con todas las protecciones encendidas desde la computadora uno "
        "para que compares paso a paso cómo se detiene el ataque que acabas de ver."
    ),
    "Voice_Hover_VerSospechosos": (
        "Has pulsado Ver Sospechosos. Este botón cierra la pantalla final y te lleva directo al tablero forense "
        "para revisar los cuatro perfiles y elegir al responsable."
    ),
    "Voice_Hover_MenuInicial": (
        "Has pulsado Menú Inicial. Este botón te regresa limpiamente al vestíbulo principal "
        "para elegir otro recorrido o cambiar los ajustes del simulador."
    ),

    # --- Controles de Navegación y Objetos 3D ---
    "Voice_Nav_Zoom": (
        "Has pulsado Agrandar o Reducir vista. Este botón acerca la pantalla frente a ti, o la devuelve a su tamaño normal, "
        "para ayudarte a leer cómodamente textos pequeños, correos y registros sin que nada de la mesa estorbe."
    ),
    "Voice_Nav_MenuVr": (
        "Has pulsado Menú Principal. Esto cierra la computadora actual, restaura la oficina "
        "y te regresa al menú de inicio para cambiar de modo o revisar opciones."
    ),
    "Voice_Nav_SalirPc": (
        "Has salido del panel de la computadora. Ahora regresas a la vista libre en tres dimensiones de la oficina "
        "para mirar alrededor o hacer clic en los objetos del escritorio."
    ),
    "Voice_Nav_IrTablero": (
        "Te estás trasladando hacia el Tablero de Sospechosos para comparar las pruebas de los cuatro implicados y marcar tu veredicto."
    ),
    "Voice_Prop_TelefonoSoc": (
        "Has usado el teléfono del anexo cuatro mil cuarenta, línea directa con el equipo de seguridad S O C. "
        "Reportar por aquí ayuda a avisar de inmediato sobre el correo falso y evita que otros compañeros lo abran, porque el equipo borra ese mensaje de toda la oficina."
    ),
    "Voice_Prop_TokenMfa": (
        "Has inspeccionado el token físico M F A. Este llavero genera una clave temporal de seis dígitos cada treinta segundos. "
        "Sirve como segunda cerradura para aprobar pagos y evita que alguien mueva dinero usando solo una contraseña robada."
    ),
    "Voice_Prop_Teleport": (
        "Has pulsado un aro verde de teletransporte. Sirve para desplazarte de un puesto a otro de la oficina de forma instantánea y cómoda, evitando mareos."
    ),
}


def decode_mp3_to_clean_wav(mp3_path: str, wav_path: str):
    """Decode Edge TTS MP3 at native 24 kHz with subtle DC/sub-rumble cleanup & headroom."""
    container = av.open(mp3_path)
    stream = next(s for s in container.streams if s.type == "audio")
    sr = stream.sample_rate
    resampler = av.AudioResampler(format="flt", layout="mono", rate=sr)
    chunks = []
    for frame in container.decode(stream):
        for rframe in resampler.resample(frame):
            chunks.append(rframe.to_ndarray().reshape(-1).astype(np.float64))
    container.close()

    sig = np.concatenate(chunks)
    if len(sig) == 0:
        raise RuntimeError(f"Empty decoded audio for {wav_path}")

    sig -= np.mean(sig)
    freqs = np.fft.rfftfreq(len(sig), 1.0 / sr)
    hp = 1.0 - np.exp(-((freqs / 65.0) ** 2))
    sig = np.fft.irfft(np.fft.rfft(sig) * hp, n=len(sig))

    pk = float(np.max(np.abs(sig)))
    if pk > 1e-6:
        sig *= (0.84 / pk)

    fade_n = min(len(sig) // 4, int(0.008 * sr))
    if fade_n > 2:
        t_f = np.linspace(0.0, np.pi * 0.5, fade_n)
        sig[:fade_n] *= np.sin(t_f) ** 2
        sig[-fade_n:] *= np.cos(t_f) ** 2
    pad = np.zeros(int(0.035 * sr), dtype=np.float64)
    sig = np.concatenate([pad, sig, pad])

    pcm = np.round(np.clip(sig, -1.0, 1.0) * 32767.0).astype("<i2")
    with wave.open(wav_path, "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(sr)
        wf.writeframes(pcm.tobytes())
    return sr, len(pcm) / float(sr), float(np.max(np.abs(sig)))


async def synthesize_one(sem: asyncio.Semaphore, key: str, text: str):
    wav_path = os.path.join(OUTPUT_DIR, f"{key}.wav")
    tmp_mp3 = wav_path + ".tmp.mp3"
    async with sem:
        for attempt in range(3):
            try:
                comm = edge_tts.Communicate(text, voice=VOICE_NAME, rate=VOICE_RATE)
                await comm.save(tmp_mp3)
                sr, dur, pk = decode_mp3_to_clean_wav(tmp_mp3, wav_path)
                if os.path.exists(tmp_mp3):
                    os.remove(tmp_mp3)
                return key, sr, dur, pk
            except Exception as exc:
                if os.path.exists(tmp_mp3):
                    os.remove(tmp_mp3)
                if attempt == 2:
                    raise RuntimeError(f"Failed {key}: {exc}") from exc
                await asyncio.sleep(1.0 * (attempt + 1))


async def main():
    os.makedirs(OUTPUT_DIR, exist_ok=True)
    existing = {os.path.splitext(os.path.basename(p))[0] for p in glob.glob(os.path.join(OUTPUT_DIR, "*.wav"))}
    defined = set(NARRATION_SCRIPTS.keys())
    missing_from_dict = sorted(existing - defined)
    extra_in_dict = sorted(defined - existing)
    if missing_from_dict:
        raise RuntimeError(f"Missing keys in NARRATION_SCRIPTS: {missing_from_dict}")
    print(f"Sync verified: {len(defined)} scripts (existing={len(existing)}, new={len(extra_in_dict)}) using {VOICE_NAME} @ rate={VOICE_RATE}")

    sem = asyncio.Semaphore(6)
    tasks = [synthesize_one(sem, k, v) for k, v in NARRATION_SCRIPTS.items()]
    results = await asyncio.gather(*tasks)
    results.sort(key=lambda r: r[0])

    total_dur = sum(r[2] for r in results)
    min_dur = min(r[2] for r in results)
    max_dur = max(r[2] for r in results)
    srs = sorted({r[1] for r in results})
    print(f"DONE: {len(results)} narration WAVs generated | sr={srs} Hz | dur min={min_dur:.2f}s max={max_dur:.2f}s total={total_dur:.1f}s")


if __name__ == "__main__":
    asyncio.run(main())
