using System;
using System.Collections.Generic;

namespace AndesSim.Audio
{
    /// <summary>
    /// Catálogo centralizado de claves de narración y subtítulos prácticos en español.
    /// Explica en lenguaje claro qué hace cada botón o defensa, cómo ayuda y qué riesgo evita (solo al pulsar).
    /// </summary>
    public static class NarrationCatalog
    {
        private static readonly Dictionary<string, string> Captions = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            // Menú Inicial y Fases
            { "Voice_01_Bienvenida", "Bienvenido a ANDES-SIM: elige Modo Ataque o Defensa. Nada se activa al mirar; pulsa cada botón para oír qué hace." },
            { "Voice_02_ModoAtaqueElegido", "Modo Ataque elegido: verás cómo un correo trampa cruza la red sin defensas hasta robar US$ 81M. Pulsa Iniciar." },
            { "Voice_03_ModoDefensaElegido", "Modo Defensa elegido: Sandbox, aviso SOC, red VLAN, Token MFA y Firewall cortan el ataque con US$ 0 pérdida." },
            { "Voice_04_GuiaPasosMenu", "Guía Rápida: 4 pasos ordenados (Correo, Claves/SIEM, Ataque vs Defensa y Tablero) para avanzar sin perderte." },
            { "Voice_05_InicioOficina", "Oficina de Pagos 3D: pulsa un monitor o aro verde para empezar en PC 1 y ver las 3 fases en la barra inferior." },

            // Menú Tabs y Botones
            { "Voice_Btn_IniciarSim", "Iniciar Simulación: cierra el menú, enciende el reloj de 3 min y abre limpiamente la PC 1." },
            { "Voice_Hover_ModoAtaque", "Modo Ataque: desactiva barreras para ver cómo un correo falso logra robar US$ 81M en SWIFT." },
            { "Voice_Hover_ModoDefensa", "Modo Defensa: enciende Sandbox, SOC, VLAN, Token MFA y Firewall para cortar el virus y evitar pérdidas." },
            { "Voice_Btn_CreditosEtica", "Créditos y Ética: Equipo 1, recursos y Leyes 30096 y 29733 del Perú en ventana limpia para uso educativo." },
            { "Voice_Btn_CerrarCreditos", "Cerrar Créditos: oculta la ficha y regresa a tu pantalla anterior sin cruzar ventanas." },
            { "Voice_Btn_MenuTab_Inicio", "Pestaña Inicio: elige Modo Ataque o Defensa, revisa tus 3 fases e inicia el simulador." },
            { "Voice_Btn_MenuTab_Mapa", "Pestaña Mapa: accesos directos a PC 1 (Correo), PC 2 (SWIFT), PC 3 (SIEM) y Tablero de Sospechosos." },
            { "Voice_Btn_MenuTab_Sospechosos", "Pestaña Sospechosos: adelanto de los 4 trabajadores implicados; pulsa cada nombre para oír su papel." },
            { "Voice_Btn_MenuTab_Guia", "Pestaña Guía: explica la vista 360°, la interacción solo por clic y el orden oficial del caso." },
            { "Voice_Btn_MenuTab_Ajustes", "Pestaña Ajustes: cambia luz de oficina, audio, prueba de voz y demo 3D del salto del virus." },
            { "Voice_Hover_QuickTp_PC1", "Ir a PC 1 (Carla): revisa el correo trampa y el Post-It para ver cómo inicia el engaño." },
            { "Voice_Hover_QuickTp_PC2", "Ir a PC 2 (SWIFT): terminal de pagos donde la red VLAN y el Token MFA evitan el robo millonario." },
            { "Voice_Hover_QuickTp_PC3", "Ir a PC 3 (SIEM): registros con hora exacta y Firewall que corta la salida hacia el atacante." },
            { "Voice_Hover_QuickTp_Tablero", "Ir al Tablero: compara pruebas a favor y en contra de cada trabajador para marcar tu veredicto." },
            { "Voice_Btn_AudioToggle", "Botón Audio: activa o silencia el sonido general y esta voz guía según prefieras." },
            { "Voice_Btn_TestVoice", "Probar Voz: reproduce una muestra clara del narrador bajando suavemente la música de fondo." },
            { "Voice_Btn_Iluminacion", "Iluminación: alterna entre Oficina Clara, SOC Cyan Neón y Ciber Nocturno para leer con comodidad." },
            { "Voice_Btn_DemoVirus", "Demo Virus 3D: muestra cómo un virus salta entre computadoras cuando no hay VLAN que corte la red." },

            // PC 1: Correo, Pistas y Post-It
            { "Voice_06_CorreoParte1", "PC 1 · Leer Correo: revisa remitente, apuro y adjunto sospechoso; luego pulsa Siguiente para marcar 3 pistas." },
            { "Voice_07_CorreoParte2", "PC 1 · Marcar 3 Pistas: pulsa cada señal (Dominio, Urgencia y .SCR) para aprender cómo evitar esa trampa." },
            { "Voice_Clue_DominioFalso", "Dominio falso: revisar qué hay tras la arroba detecta impostores y evita abrir correos que fingen ser oficiales." },
            { "Voice_Clue_Urgencia", "Urgencia artificial: reconocer la presión de apuro ayuda a frenar, verificar con calma y evitar errores." },
            { "Voice_Clue_ArchivoScr", "Archivo .SCR: es un programa ejecutable disfrazado de CV; detectarlo evita instalar un virus al hacer doble clic." },
            { "Voice_08_SenalDetectada", "Pista registrada en tu expediente. Pulsa las señales restantes para terminar de revisar el correo." },
            { "Voice_09_TresSenalesCompletas", "3/3 señales marcadas: revisa el Post-It, simula el ataque o activa el Modo Defensa." },
            { "Voice_10_AtaqueDetonado", "Ataque detonado en PC 1: el virus copia la clave del Post-It y cruza la red hacia PC 2 (SWIFT)." },
            { "Voice_13_PostItEvidencia", "Post-It de claves: anotar contraseñas en papel permite copiarlas fácilmente; usar Token MFA evita el abuso." },

            // PC 2: SWIFT (Ataque)
            { "Voice_14_TerminalSwift", "PC 2 (SWIFT): red de pagos internacionales MT103 con giro falso de US$ 81M. Pulsa las 3 fallas abajo." },
            { "Voice_Swift_Fail1_Destino", "Destino anómalo (Filipinas): alertas por monto y país inusual congelan el pago y evitan que salga el dinero." },
            { "Voice_Swift_Fail2_RedPlana", "Red plana sin VLAN: sin corte entre oficinas, el virus del correo cruzó libremente hacia los pagos SWIFT." },
            { "Voice_Swift_Fail3_SinMfa", "Sin Token MFA: bastó la clave copiada del papel; un código físico cada 30s habría bloqueado la operación." },
            { "Voice_Swift_EjecutarGiro", "Ejecutar Giro MT103: envía el desvío simulado de US$ 81M y te lleva a PC 3 para ver los registros SIEM." },

            // PC 3: SIEM y Resumen
            { "Voice_15_ConsolaSiem", "PC 3 (SIEM): tablero central con la hora exacta del virus, el giro SWIFT y la fuga externa. Pulsa las 3 huellas." },
            { "Voice_Siem_Ind1_IpC2", "IP atacante 185.130.44.82: identificarla permite que el Firewall corte de golpe el control remoto enemigo." },
            { "Voice_Siem_Ind2_Svchost", "Proceso falso svchost_upd.exe: imita a Windows para ocultarse; vigilarlo evita espionaje silencioso." },
            { "Voice_Siem_Ind3_Ssl443", "Puerto 443 SSL: disfraza el robo de datos como tráfico web normal; vigilar salidas evita fugas ocultas." },
            { "Voice_11_RoboConsumado", "Resumen de Ataque (3/3 fases): pulsa Ver Modo Defensa para ver cómo cada barrera corta el robo." },

            // Modo Defensa (PC 1, PC 2, PC 3)
            { "Voice_12_CuarentenaSandbox", "Cuarentena Sandbox: abre el archivo en una PC virtual cerrada aparte de la red y evita infectar la oficina." },
            { "Voice_Def_PC1_Intro", "Defensa Fase 1 (PC 1): pulsa los 3 controles para ver cómo Sandbox y el aviso SOC detienen el correo trampa." },
            { "Voice_Def_PC1_Chk1_Sandbox", "Sandbox: prueba el archivo en una máquina virtual aislada para detectar el virus y destruirlo sin tocar tu PC real." },
            { "Voice_Def_PC1_Chk2_ReporteSoc", "Reporte SOC (Anexo 4040): avisa a seguridad para borrar el correo trampa de las 16 PCs y evitar que otros caigan." },
            { "Voice_Def_PC1_Chk3_SinEjecucion", "PC 1 Limpia: el archivo fue bloqueado antes de abrirse, evitando robo de claves y cortando el problema de raíz." },
            { "Voice_Def_PC2_Intro", "Defensa Fase 2 (PC 2): pulsa los 3 controles para ver cómo Token MFA y la red VLAN protegen el dinero SWIFT." },
            { "Voice_Def_PC2_Chk1_Mfa", "Token MFA: genera un código nuevo de 6 dígitos cada 30s; evita que alguien saque dinero con una clave copiada." },
            { "Voice_Def_PC2_Chk2_Vlan", "Red VLAN: divide y corta la conexión entre correo y SWIFT, encerrando el virus para evitar que salte al dinero." },
            { "Voice_Def_PC2_Chk3_GiroBloqueado", "Giro bloqueado: el corte de red VLAN y el Token MFA rechazaron el robo de US$ 81M en milisegundos." },
            { "Voice_Def_PC3_Intro", "Defensa Fase 3 (PC 3): pulsa los 3 controles para ver cómo Firewall y SIEM cierran la salida externa." },
            { "Voice_Def_PC3_Chk1_Firewall", "Firewall: muralla en la salida a internet que corta toda conexión con el atacante y evita control remoto o fuga." },
            { "Voice_Def_PC3_Chk2_AlertaSiem", "Alerta SIEM: junta en una pantalla los avisos de correo, VLAN y Firewall para evitar que algo pase sin atención." },
            { "Voice_Def_PC3_Chk3_AuditoriaOk", "Auditoría OK: todas las barreras actuaron en equipo (0 PCs infectadas, US$ 0 perdidos). Completa o ve al Tablero." },
            { "Voice_16_DefensaActivada", "Barrera defensiva activada y registrada en tu progreso de protección bancaria." },
            { "Voice_17_TodasDefensasActivas", "3/3 defensas activas (Sandbox, SOC y Token MFA): se corta el paso del virus y se evita cualquier robo." },
            { "Voice_18_ConsolaDefensaZona", "Zona de vigilancia SOC: supervisa alertas del banco y barreras que bloquean conexiones peligrosas." },

            // Tablero, Navegación y Final
            { "Voice_19_TableroSospechosos", "Tablero de Sospechosos: pulsa cada nombre para oír pruebas a favor/en contra y elige al responsable." },
            { "Voice_Suspect_SamuelTorres", "Ing. Samuel Torres (Seguridad TI): pidió Sandbox 3 veces, pero no configuró la red VLAN que cortaba el salto a SWIFT." },
            { "Voice_Suspect_HugoBenavides", "Lic. Hugo Benavides (Operaciones): priorizó rapidez y pidió retirar filtros por presupuesto dejando el banco expuesto." },
            { "Voice_Suspect_CarlaMendoza", "Carla Mendoza (Operadora): dejó su clave en Post-It, pero sufrió presión de phishing sin Token MFA ni guía." },
            { "Voice_Suspect_RenzoAliaga", "Renzo Aliaga (Soporte Externo): manipuló cables bajo PC 1, vio el Post-It y entró de noche sin supervisión." },
            { "Voice_Suspect_HipotesisGuardada", "Elegir Responsable: registra oficialmente tu veredicto forense con base en las pruebas recolectadas." },
            { "Voice_20_FinalAtaque", "Final Modo Ataque: 3 PCs infectadas y US$ 81M robados. Pulsa Probar Modo Defensa para ver cómo evitarlo." },
            { "Voice_21_FinalDefensa", "Final Modo Defensa: Sandbox, SOC, red VLAN, Token MFA y Firewall lograron 0 PCs infectadas y US$ 0 robados." },
            { "Voice_Hover_ProbarDefensa", "Probar Modo Defensa: reinicia la oficina con todas las protecciones encendidas desde PC 1 para comparar." },
            { "Voice_Hover_VerSospechosos", "Ver Sospechosos: cierra el resultado y te lleva al Tablero para revisar perfiles y marcar tu decisión." },
            { "Voice_Hover_MenuInicial", "Menú Inicial: regresa limpiamente al vestíbulo principal para elegir otro modo o ajustes." },
            { "Voice_Nav_Zoom", "Agrandar / Reducir [Q]: acerca el panel para leer cómodo sin que estorben objetos de la mesa." },
            { "Voice_Nav_MenuVr", "Menú Principal: cierra la PC actual, restaura la oficina y regresa al menú de inicio." },
            { "Voice_Nav_SalirPc", "Salir de PC: cierra la pantalla y vuelve a la oficina 3D libre para explorar el escritorio." },
            { "Voice_Nav_IrTablero", "Trasladándote al Tablero de Sospechosos para comparar las pruebas y marcar tu veredicto." },
            { "Voice_Prop_TelefonoSoc", "Teléfono Anexo 4040 (SOC): avisa a seguridad para borrar el correo falso de las 16 PCs y evitar más contagios." },
            { "Voice_Prop_TokenMfa", "Token MFA físico: genera una clave nueva cada 30s como segunda cerradura para evitar pagos con clave robada." },
            { "Voice_Prop_Teleport", "Aro verde de teletransporte: te mueve de un puesto a otro al instante y con comodidad evitando mareos." }
        };

        public static string GetCaption(string clipKey)
        {
            if (string.IsNullOrEmpty(clipKey)) return string.Empty;
            return Captions.TryGetValue(clipKey, out string caption) ? caption : string.Empty;
        }
    }
}
