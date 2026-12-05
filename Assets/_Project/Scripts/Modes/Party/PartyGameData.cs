using UnityEngine;

namespace GasSafari.Modes
{
    // Un minijuego de Fiesta (docs/06 §1). Los crea "Gas Safari/Setup/Crear minijuegos de Fiesta (M7)" en Data/Party.
    // Los valores marcados como provisionales están documentados en docs/06.
    [CreateAssetMenu(menuName = "Gas Safari/Party Game", fileName = "Party_")]
    public class PartyGameData : ScriptableObject
    {
        [Tooltip("goal, king, fishing, bubble, coconut, bump, relay, shot: claves party.<id>.name/desc")] public string id;
        [Tooltip("Escena en Scenes/Juego/Fiesta (docs/10 §3)")] public string sceneName;
        public int order;
        [Tooltip("Ya tiene escena y reglas; si no, la ficha dice Próximamente")] public bool implemented;
        public string icon = "Icon_Mode_M5_Fiesta";

        [Header("Participantes (docs/06: 2-4, los bots completan)")]
        public int minPlayers = 2;
        public int maxPlayers = 4;
        [Tooltip("Balsa-Gol: 1 vs 1 o 2 vs 2, nunca un número impar")] public bool evenPlayers;

        [Header("Reglas")]
        [Tooltip("Segundos de juego (0 = sin límite). Balsa-Gol 180, Pesca de Mangos 90")] public float durationSeconds;
        [Tooltip("Puntos que terminan el minijuego (Balsa-Gol: 5 goles; 0 = sin límite)")] public int targetScore;
        [Tooltip("Rondas ganadas que dan la victoria (Rey de la Balsa: mejor de 3 = 2)")] public int roundsToWin;
        [Tooltip("Provisional: máximo de rondas si hay empates (Rey de la Balsa)")] public int maxRounds;
        [Tooltip("Provisional: segundos máximos de una ronda; al terminar la ronda queda sin ganador")] public float roundSeconds;

        [Header("Balsa-Gol (provisional salvo lo indicado)")]
        [Tooltip("Radio de la pelota de playa gigante (m)")] public float ballRadius = 1.4f;
        public float ballMass = 2f;
        [Tooltip("Segundos entre un gol y el saque")] public float goalPauseSeconds = 2.5f;
        [Tooltip("Saque neutral: si la pelota se mueve menos de ballStallDistance en estos segundos, vuelve al centro")] public float ballStallSeconds = 5f;
        [Tooltip("Metros en horizontal que debe moverse la pelota en ballStallSeconds (flotando nunca está del todo quieta)")] public float ballStallDistance = 1.5f;
        [Tooltip("Segundos antes de reconsiderar quién presiona la pelota")] public float botAttackSeconds = 7f;
        public float botFlankDistance = 6f;
        public float botApproachSpeed = 4f;
        public float botShotSpeed = 7f;
        [Range(0f, 1f)] public float botGasReserve = 0.3f;

        [Header("Rey de la Balsa")]
        [Tooltip("docs/06: cada pedo empuja a los animales a menos de 2.5 m")] public float pushRadius = 2.5f;
        [Tooltip("Provisional: velocidad horizontal con que sale despedido el empujado (m/s)")] public float pushSpeed = 3.5f;
        [Tooltip("Provisional: giro de la balsa (grados por segundo)")] public float spinDegreesPerSecond = 30f;

        [Header("Pesca de Mangos (provisional)")]
        [Tooltip("Mangos flotando a la vez")] public int mangosAtOnce = 8;
        [Tooltip("Segundos hasta que aparece otro mango tras recoger uno")] public float mangoRespawnSeconds = 1.5f;
        [Tooltip("Skill game-modes: mini balsa de radio 1 m y 1 asiento")] public float miniRaftRadius = 1f;

        [Header("Carrera de Burbujas (provisional salvo lo indicado)")]
        [Tooltip("docs/06: 3 vueltas")] public int laps = 3;
        [Tooltip("docs/05 P05: la gaseosa hace flotar la balsa a 1 m sobre el agua; aquí no se acaba")] public float bubbleHover = 1f;
        [Tooltip("Segundos que tienen los demás para llegar después del primero")] public float finishGraceSeconds = 20f;
        [Tooltip("Tope de la carrera; después cuenta lo que avanzó cada uno")] public float raceLimitSeconds = 240f;
        [Tooltip("Segundos en el agua antes de que la burbuja devuelva al animal a su mini balsa")] public float overboardReturnSeconds = 2.5f;
        [Tooltip("Si una balsa avanza menos de 1 m en estos segundos, vuelve a la pista donde estaba")] public float stuckSeconds = 8f;
        [Tooltip("Segundos hasta que reaparece un frijol de la pista")] public float pickupRespawnSeconds = 4f;

        [Header("Coco Caliente (provisional)")]
        [Tooltip("La mecha dura un valor al azar entre estos dos (s)")] public float fuseMinSeconds = 8f;
        public float fuseMaxSeconds = 14f;
        [Tooltip("Segundos que debe esperar quien recibe el coco antes de pasarlo")] public float passCooldown = 0.8f;
        [Tooltip("Velocidad horizontal con que sale volando quien tiene el coco al explotar (m/s)")] public float blastSpeed = 6f;

        [Header("Balsa Chocona (provisional, M10-02)")]
        [Tooltip("Velocidad de acercamiento mínima para que un choque cuente (m/s)")] public float bumpMinSpeed = 1.5f;
        [Tooltip("Velocidad con que sale al agua el animal chocado (m/s)")] public float bumpKnockSpeed = 3f;
        [Tooltip("Segundos en que la misma pareja no vuelve a puntuar")] public float bumpPairCooldown = 1.5f;
        [Tooltip("Segundos en el agua antes de volver a la mini balsa")] public float bumpReturnSeconds = 2f;
        [Tooltip("Frijoles P01 flotando a la vez")] public int bumpBeans = 4;

        [Header("Relevo de Pedos (provisional, M10-02)")]
        [Tooltip("Tramos de la carrera (ida y vuelta = 2)")] public int relayLegs = 4;
        [Tooltip("Metros del final del carril que cuentan como zona de relevo")] public float relayZone = 3f;

        [Header("Tiro al Coco (provisional, M10-02)")]
        [Tooltip("Velocidad del coco disparado con toque o ráfaga (m/s)")] public float shotSpeed = 16f;
        [Tooltip("Velocidad del coco disparado con el pedo cargado (m/s)")] public float shotChargedSpeed = 22f;
        [Tooltip("Elevación del disparo (grados)")] public float shotElevation = 8f;
        [Tooltip("Segundos mínimos entre dos disparos del mismo jugador")] public float shotCooldown = 0.4f;
        [Tooltip("Segundos hasta que el coco derribado vuelve a su poste")] public float targetRespawnSeconds = 3f;
        [Tooltip("Puntos del coco dorado")] public int goldenPoints = 3;

        public string NameKey => "party." + id + ".name";
        public string DescKey => "party." + id + ".desc";
    }
}
