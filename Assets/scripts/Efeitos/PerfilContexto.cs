using UnityEngine;

namespace CaminhosDeAngola.Efeitos
{
    /// <summary>
    /// O "clima" de cada cena: cor da poeira que o jogador levanta, particulas
    /// do ambiente (motes e bruma), vento e quanto o ambiente reage ao
    /// Esquecimento. Para mudar o ambiente de um nivel basta editar aqui.
    /// As cenas sao reconhecidas pelo nome (as mesmas da Build Settings).
    /// </summary>
    public sealed class PerfilContexto
    {
        public string nome = "Padrao";

        // Chao: poeira que o jogador levanta.
        public Color corPoeira = new Color(0.80f, 0.74f, 0.64f, 1f);
        public bool chaoMolhado;

        // Motes: particulas pequenas (po, ervas secas, gotas, brilhos).
        public bool temMotes;
        public Color motesCorA = Color.white;
        public Color motesCorB = Color.white;
        public Vector2 motesTamanho = new Vector2(0.05f, 0.12f);
        public Vector2 motesVida = new Vector2(4f, 8f);
        public float motesDensidade = 8f;     // particulas vivas por 100 unidades quadradas
        public float motesGravidade;
        public float motesRuido = 0.3f;

        // Bruma: manchas grandes e suaves.
        public bool temBruma;
        public Color brumaCor = new Color(1f, 1f, 1f, 0.1f);
        public Vector2 brumaTamanho = new Vector2(4f, 8f);
        public Vector2 brumaVida = new Vector2(8f, 14f);
        public float brumaDensidade = 1f;
        public float brumaGravidade;

        // Vento: velocidade base (unidades por segundo) e variacao ao longo do tempo.
        public Vector2 vento = new Vector2(0.5f, 0f);
        public float rajada = 0.6f;

        // Quanto o ambiente reage ao Esquecimento (0 = ignora a nevoa, 1 = reage por completo).
        public float reaccaoNevoa = 1f;

        public static readonly PerfilContexto Padrao = new PerfilContexto();

        /// <summary>Devolve o perfil da cena (ou o padrao, sem ambiente, se a cena nao tiver um).</summary>
        public static PerfilContexto Para(string cena)
        {
            switch (cena)
            {
                case "SampleScene": return Luanda();
                case "Huila": return Huila();
                case "Malanje": return Malanje();
                case "SalaMemoria": return SalaMemoria();
                case "MenuPrincipal": return Menu();
                default: return Padrao;
            }
        }

        // Luanda: terra vermelha, po quente e uma bruma de calor muito leve.
        private static PerfilContexto Luanda()
        {
            return new PerfilContexto
            {
                nome = "Luanda",
                corPoeira = new Color(0.82f, 0.60f, 0.42f, 1f),
                temMotes = true,
                motesCorA = new Color(0.98f, 0.82f, 0.58f, 0.55f),
                motesCorB = new Color(0.85f, 0.58f, 0.38f, 0.45f),
                motesTamanho = new Vector2(0.05f, 0.14f),
                motesVida = new Vector2(4f, 8f),
                motesDensidade = 10f,
                motesRuido = 0.25f,
                temBruma = true,
                brumaCor = new Color(0.95f, 0.80f, 0.62f, 0.07f),
                brumaTamanho = new Vector2(5f, 9f),
                brumaVida = new Vector2(9f, 15f),
                brumaDensidade = 0.9f,
                vento = new Vector2(0.7f, 0.05f),
                rajada = 0.9f,
                reaccaoNevoa = 1f
            };
        }

        // Huila (Tundavala): altitude, vento forte, ervas secas e bruma fria.
        private static PerfilContexto Huila()
        {
            return new PerfilContexto
            {
                nome = "Huila",
                corPoeira = new Color(0.72f, 0.68f, 0.60f, 1f),
                temMotes = true,
                motesCorA = new Color(0.80f, 0.72f, 0.42f, 0.6f),
                motesCorB = new Color(0.55f, 0.50f, 0.28f, 0.5f),
                motesTamanho = new Vector2(0.06f, 0.16f),
                motesVida = new Vector2(3f, 6f),
                motesDensidade = 9f,
                motesRuido = 0.5f,
                temBruma = true,
                brumaCor = new Color(0.85f, 0.90f, 0.96f, 0.10f),
                brumaTamanho = new Vector2(6f, 11f),
                brumaVida = new Vector2(9f, 15f),
                brumaDensidade = 1.4f,
                vento = new Vector2(1.8f, 0.1f),
                rajada = 1.6f,
                reaccaoNevoa = 1f
            };
        }

        // Malanje (Kalandula): ar humido, salpicos de agua e vapor a subir.
        private static PerfilContexto Malanje()
        {
            return new PerfilContexto
            {
                nome = "Malanje",
                corPoeira = new Color(0.70f, 0.78f, 0.72f, 1f),
                chaoMolhado = true,
                temMotes = true,
                motesCorA = new Color(0.85f, 0.95f, 1.00f, 0.65f),
                motesCorB = new Color(0.60f, 0.85f, 0.95f, 0.55f),
                motesTamanho = new Vector2(0.04f, 0.10f),
                motesVida = new Vector2(2f, 4.5f),
                motesDensidade = 12f,
                motesGravidade = 0.1f,
                motesRuido = 0.3f,
                temBruma = true,
                brumaCor = new Color(0.92f, 0.97f, 1f, 0.12f),
                brumaTamanho = new Vector2(3f, 7f),
                brumaVida = new Vector2(6f, 10f),
                brumaDensidade = 1.8f,
                brumaGravidade = -0.03f,
                vento = new Vector2(0.25f, 0.15f),
                rajada = 0.5f,
                reaccaoNevoa = 1f
            };
        }

        // Sala da Memoria: fragmentos de memoria a flutuar, tons dourados e azuis.
        private static PerfilContexto SalaMemoria()
        {
            return new PerfilContexto
            {
                nome = "SalaMemoria",
                corPoeira = new Color(0.55f, 0.50f, 0.78f, 1f),
                temMotes = true,
                motesCorA = new Color(1.00f, 0.85f, 0.40f, 0.75f),
                motesCorB = new Color(0.50f, 0.85f, 1.00f, 0.75f),
                motesTamanho = new Vector2(0.06f, 0.16f),
                motesVida = new Vector2(5f, 10f),
                motesDensidade = 8f,
                motesGravidade = -0.03f,
                motesRuido = 0.8f,
                temBruma = true,
                brumaCor = new Color(0.35f, 0.30f, 0.60f, 0.14f),
                brumaTamanho = new Vector2(5f, 9f),
                brumaVida = new Vector2(10f, 16f),
                brumaDensidade = 1.2f,
                vento = new Vector2(0.1f, 0.05f),
                rajada = 0.3f,
                reaccaoNevoa = 0.5f
            };
        }

        // Menu: brilhos dourados a subir devagar, sem bruma.
        private static PerfilContexto Menu()
        {
            return new PerfilContexto
            {
                nome = "Menu",
                temMotes = true,
                motesCorA = new Color(1.00f, 0.85f, 0.45f, 0.7f),
                motesCorB = new Color(1.00f, 0.60f, 0.30f, 0.6f),
                motesTamanho = new Vector2(0.05f, 0.13f),
                motesVida = new Vector2(5f, 9f),
                motesDensidade = 6f,
                motesGravidade = -0.03f,
                motesRuido = 0.4f,
                vento = new Vector2(0.15f, 0.05f),
                rajada = 0.3f,
                reaccaoNevoa = 0f
            };
        }
    }
}
