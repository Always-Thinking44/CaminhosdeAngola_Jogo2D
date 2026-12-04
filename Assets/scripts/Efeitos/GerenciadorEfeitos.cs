using UnityEngine;
using UnityEngine.SceneManagement;

namespace CaminhosDeAngola.Efeitos
{
    public enum Efeito
    {
        Zimbo, ItemHistorico, Pensador,     // recolhas
        Dano, Reaparecer, Checkpoint,       // vidas
        Salto, Aterragem, Passo,            // jogador
        Disparo, ImpactoBala                // atirador
    }

    /// <summary>
    /// Sistema de particulas do jogo. Cria-se sozinho ao arrancar (nao precisa
    /// de estar em nenhuma cena) e sobrevive entre cenas, tal como o
    /// GerenciadorAudio. Todas as particulas sao geradas por codigo: nao ha
    /// prefabs nem texturas para gerir.
    ///
    /// Uso:  GerenciadorEfeitos.Tocar(Efeito.Zimbo, posicao);
    ///
    /// Em cada cena nova escolhe o perfil de contexto (PerfilContexto), liga a
    /// poeira ao jogador e arranca o ambiente (AmbienteVivo).
    /// Cinco sistemas partilhados chegam para todos os efeitos: faiscas,
    /// brilhos, poeira, motes e aneis.
    /// </summary>
    public class GerenciadorEfeitos : MonoBehaviour
    {
        private const string ChaveDensidade = "densidade_particulas";
        private const int OrdemBase = 60;

        private static readonly Color Dourado = new Color(1f, 0.80f, 0.20f, 1f);
        private static readonly Color AmareloClaro = new Color(1f, 0.95f, 0.60f, 1f);
        private static readonly Color AmareloAngola = new Color(1f, 0.80f, 0f, 1f);
        private static readonly Color VermelhoAngola = new Color(0.82f, 0.05f, 0.18f, 1f);
        private static readonly Color Brasa = new Color(1f, 0.45f, 0.15f, 1f);
        private static readonly Color AzulMemoria = new Color(0.65f, 0.85f, 1f, 1f);
        private static readonly Color GotaAgua = new Color(0.80f, 0.93f, 1f, 1f);

        public static GerenciadorEfeitos Instancia { get; private set; }

        private static float densidade = -1f;

        /// <summary>
        /// Quantidade de particulas, de 0.2 a 1 (guardada). Serve para um futuro
        /// menu de opcoes ("Efeitos: baixo / alto") em computadores mais fracos.
        /// </summary>
        public static float Densidade
        {
            get
            {
                if (densidade < 0f) densidade = Mathf.Clamp(PlayerPrefs.GetFloat(ChaveDensidade, 1f), 0.2f, 1f);
                return densidade;
            }
            set
            {
                densidade = Mathf.Clamp(value, 0.2f, 1f);
                PlayerPrefs.SetFloat(ChaveDensidade, densidade);
            }
        }

        private ParticleSystem faiscas;
        private ParticleSystem brilhos;
        private ParticleSystem poeira;
        private ParticleSystem motes;
        private ParticleSystem aneis;
        private AmbienteVivo ambiente;
        private PerfilContexto perfil = PerfilContexto.Padrao;
        private bool pronto;
        private Material materialSuave;

        /// <summary>Perfil da cena actual.</summary>
        public PerfilContexto Perfil => perfil;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Criar()
        {
            if (Instancia != null) return;

            var go = new GameObject("GerenciadorEfeitos");
            DontDestroyOnLoad(go);
            go.AddComponent<GerenciadorEfeitos>();
        }

        /// <summary>Toca um efeito. Seguro de chamar mesmo que o gestor ainda nao esteja pronto.</summary>
        /// <param name="intensidade">0 a 1 (usado na aterragem).</param>
        /// <param name="direccao">-1 esquerda, 1 direita (passos e disparo).</param>
        public static void Tocar(Efeito efeito, Vector3 posicao, float intensidade = 1f, float direccao = 0f)
        {
            if (Instancia != null) Instancia.Executar(efeito, posicao, intensidade, direccao);
        }

        private void Awake()
        {
            if (Instancia != null && Instancia != this)
            {
                Destroy(gameObject);
                return;
            }

            Instancia = this;

            CriarSistemas();

            GameObject objectoAmbiente = new GameObject("Ambiente");
            objectoAmbiente.transform.SetParent(transform, false);
            ambiente = objectoAmbiente.AddComponent<AmbienteVivo>();

            if (pronto) ambiente.Iniciar(materialSuave, OrdemBase - 20);

            SceneManager.sceneLoaded += AoCarregarCena;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= AoCarregarCena;
            if (Instancia == this) Instancia = null;
        }

        private void CriarSistemas()
        {
            Material suave = FabricaParticulas.CriarMaterial(FabricaParticulas.Forma.Suave);
            materialSuave = suave;
            Material faisca = FabricaParticulas.CriarMaterial(FabricaParticulas.Forma.Faisca);
            Material anel = FabricaParticulas.CriarMaterial(FabricaParticulas.Forma.Anel);

            if (suave == null || faisca == null || anel == null)
            {
                Debug.LogWarning("GerenciadorEfeitos: shader Sprites/Default nao encontrado; sem particulas.", this);
                return;
            }

            faiscas = FabricaParticulas.CriarSistema(transform, "Faiscas", faisca, 300, 1.4f,
                FabricaParticulas.Curva(1f, 0.8f, 0f, 0.3f),
                FabricaParticulas.Degrade(1f, 1f, 0.5f, 0f),
                false, 0f, OrdemBase + 2);

            brilhos = FabricaParticulas.CriarSistema(transform, "Brilhos", suave, 80, 0f,
                FabricaParticulas.Curva(0.5f, 1f, 1.4f, 0.3f),
                FabricaParticulas.Degrade(0f, 1f, 0.15f, 0f),
                false, 0f, OrdemBase + 1);

            poeira = FabricaParticulas.CriarSistema(transform, "Poeira", suave, 400, -0.05f,
                FabricaParticulas.Curva(0.4f, 1f, 1.5f, 0.5f),
                FabricaParticulas.Degrade(0f, 1f, 0.2f, 0f),
                true, 0.3f, OrdemBase - 1);

            motes = FabricaParticulas.CriarSistema(transform, "Motes", suave, 300, -0.12f,
                FabricaParticulas.Curva(0.2f, 1f, 0.1f, 0.35f),
                FabricaParticulas.Degrade(0f, 1f, 0.25f, 0f),
                true, 0.5f, OrdemBase + 1);

            aneis = FabricaParticulas.CriarSistema(transform, "Aneis", anel, 40, 0f,
                FabricaParticulas.Curva(0.15f, 0.75f, 1f, 0.35f),
                FabricaParticulas.Degrade(0.9f, 0.8f, 0.3f, 0f),
                false, 0f, OrdemBase + 1);

            pronto = true;
        }

        // ---------------------------------------------------------------
        // Cenas
        // ---------------------------------------------------------------

        private void AoCarregarCena(Scene cena, LoadSceneMode modo)
        {
            if (modo != LoadSceneMode.Single) return;

            perfil = PerfilContexto.Para(cena.name);

            if (pronto)
            {
                faiscas.Clear();
                brilhos.Clear();
                poeira.Clear();
                motes.Clear();
                aneis.Clear();
            }

            GameObject jogador = GameObject.FindGameObjectWithTag("Player");
            if (jogador != null && jogador.GetComponent<Rigidbody2D>() != null
                && jogador.GetComponent<EfeitosJogador>() == null)
            {
                jogador.AddComponent<EfeitosJogador>();
            }

            if (ambiente != null && pronto)
            {
                Jogo.Nevoa nevoa = FindFirstObjectByType<Jogo.Nevoa>();
                ambiente.Aplicar(perfil, jogador != null ? jogador.transform : null, nevoa);
            }
        }

        /// <summary>
        /// Poe os efeitos na mesma camada de desenho que o jogador: a poeira fica
        /// atras dele e as faiscas e brilhos a frente (sempre abaixo da nevoa).
        /// </summary>
        public void SincronizarCamadas(SpriteRenderer desenhoJogador)
        {
            if (!pronto || desenhoJogador == null) return;

            int ordem = Mathf.Min(desenhoJogador.sortingOrder, 90);
            int camada = desenhoJogador.sortingLayerID;

            Definir(poeira, camada, ordem - 1);
            Definir(brilhos, camada, ordem + 1);
            Definir(aneis, camada, ordem + 1);
            Definir(motes, camada, ordem + 1);
            Definir(faiscas, camada, ordem + 2);
        }

        private static void Definir(ParticleSystem sistema, int camada, int ordem)
        {
            ParticleSystemRenderer desenho = sistema.GetComponent<ParticleSystemRenderer>();
            desenho.sortingLayerID = camada;
            desenho.sortingOrder = ordem;
        }

        // ---------------------------------------------------------------
        // Efeitos
        // ---------------------------------------------------------------

        private void Executar(Efeito efeito, Vector3 posicao, float intensidade, float direccao)
        {
            if (!pronto) return;

            posicao.z = 0f;

            switch (efeito)
            {
                case Efeito.Zimbo: EfeitoZimbo(posicao); break;
                case Efeito.ItemHistorico: EfeitoItemHistorico(posicao); break;
                case Efeito.Pensador: EfeitoPensador(posicao); break;
                case Efeito.Dano: EfeitoDano(posicao); break;
                case Efeito.Reaparecer: EfeitoReaparecer(posicao); break;
                case Efeito.Checkpoint: EfeitoCheckpoint(posicao); break;
                case Efeito.Salto: EfeitoSalto(posicao); break;
                case Efeito.Aterragem: EfeitoAterragem(posicao, Mathf.Clamp01(intensidade)); break;
                case Efeito.Passo: EfeitoPasso(posicao, direccao); break;
                case Efeito.Disparo: EfeitoDisparo(posicao, direccao); break;
                case Efeito.ImpactoBala: EfeitoImpactoBala(posicao); break;
            }
        }

        // Moeda: faiscas douradas e um aro rapido.
        private void EfeitoZimbo(Vector3 p)
        {
            Brilho(p, 0.9f, 0.35f, new Color(1f, 0.85f, 0.3f, 0.6f));
            Rebentar(faiscas, p, 9, 2f, 4.5f, 0.45f, 0.85f, 0.14f, 0.26f, Dourado, AmareloClaro, 0f, 360f);
            Anel(p, 1.1f, 0.4f, new Color(1f, 0.9f, 0.5f, 0.7f));
        }

        // Item historico: cerimonia maior, com as cores da bandeira (amarelo e vermelho).
        private void EfeitoItemHistorico(Vector3 p)
        {
            Brilho(p, 3.2f, 1f, new Color(1f, 0.75f, 0.25f, 0.65f));
            Anel(p, 4.2f, 0.9f, new Color(1f, 0.85f, 0.3f, 0.8f));
            Anel(p, 2.6f, 0.65f, new Color(0.9f, 0.2f, 0.2f, 0.7f));
            Rebentar(faiscas, p, 22, 2.5f, 6.5f, 0.6f, 1.1f, 0.16f, 0.3f, AmareloAngola, VermelhoAngola, 0f, 360f);
            Rebentar(motes, p, 14, 0.4f, 1.6f, 1.6f, 2.8f, 0.2f, 0.4f, Dourado, AmareloClaro, 40f, 140f);
        }

        // O Pensador: pulso calmo e azulado, a afastar o Esquecimento.
        private void EfeitoPensador(Vector3 p)
        {
            Brilho(p, 4.5f, 1.2f, new Color(0.7f, 0.88f, 1f, 0.5f));
            Anel(p, 6f, 1.2f, new Color(0.8f, 0.92f, 1f, 0.7f));
            Anel(p, 3.5f, 0.85f, new Color(1f, 1f, 1f, 0.6f));
            Rebentar(motes, p, 18, 0.6f, 2.2f, 1.8f, 3f, 0.2f, 0.45f, AzulMemoria, Color.white, 0f, 360f);
        }

        // Perder uma vida: brasas e fumo avermelhado onde o jogador estava.
        private void EfeitoDano(Vector3 p)
        {
            Brilho(p, 1.8f, 0.35f, new Color(1f, 0.25f, 0.2f, 0.7f));
            Rebentar(faiscas, p, 16, 3f, 7f, 0.35f, 0.7f, 0.14f, 0.28f, Brasa, VermelhoAngola, 0f, 360f);
            Rebentar(poeira, p, 6, 0.8f, 2.2f, 0.5f, 0.9f, 0.4f, 0.7f,
                new Color(0.45f, 0.12f, 0.1f, 0.5f), new Color(0.3f, 0.3f, 0.3f, 0.4f), 0f, 360f);
        }

        // Voltar ao checkpoint: luz suave a subir.
        private void EfeitoReaparecer(Vector3 p)
        {
            Brilho(p, 2.4f, 0.8f, new Color(0.75f, 0.9f, 1f, 0.55f));
            Anel(p, 2.2f, 0.7f, new Color(0.85f, 0.95f, 1f, 0.7f));
            Rebentar(motes, p, 12, 0.3f, 1.2f, 0.9f, 1.6f, 0.15f, 0.3f, AzulMemoria, Color.white, 60f, 120f);
        }

        // Checkpoint activado: aro dourado e brilhos a subir.
        private void EfeitoCheckpoint(Vector3 p)
        {
            Anel(p, 2.4f, 0.8f, new Color(1f, 0.85f, 0.3f, 0.7f));
            Rebentar(motes, p, 10, 0.5f, 1.4f, 1.4f, 2.4f, 0.18f, 0.34f, Dourado, AmareloClaro, 55f, 125f);
            Rebentar(faiscas, p, 6, 1.5f, 3.5f, 0.4f, 0.8f, 0.12f, 0.2f, Dourado, AmareloClaro, 30f, 150f);
        }

        // Salto: duas nuvens baixas, uma para cada lado.
        private void EfeitoSalto(Vector3 p)
        {
            Color a = CorPoeira(0.55f);
            Color b = CorPoeira(0.4f);

            Rebentar(poeira, p, 2, 0.6f, 1.6f, 0.4f, 0.7f, 0.25f, 0.42f, a, b, 155f, 185f);
            Rebentar(poeira, p, 2, 0.6f, 1.6f, 0.4f, 0.7f, 0.25f, 0.42f, a, b, -5f, 25f);
            Salpicos(p, 4);
        }

        // Aterragem: quanto mais alta a queda, maior e mais larga a nuvem.
        private void EfeitoAterragem(Vector3 p, float forca)
        {
            Color a = CorPoeira(0.6f);
            Color b = CorPoeira(0.4f);
            int cada = 2 + Mathf.RoundToInt(forca * 5f);
            float velocidadeMaxima = 1.8f + forca * 2.2f;
            float tamanhoMaximo = 0.45f + forca * 0.3f;

            Rebentar(poeira, p, cada, 0.8f, velocidadeMaxima, 0.5f, 0.9f, 0.3f, tamanhoMaximo, a, b, 155f, 185f);
            Rebentar(poeira, p, cada, 0.8f, velocidadeMaxima, 0.5f, 0.9f, 0.3f, tamanhoMaximo, a, b, -5f, 25f);
            Salpicos(p, 3 + Mathf.RoundToInt(forca * 6f));
        }

        // Passo: um fio de poeira para tras, mais ou menos de dois em dois passos.
        private void EfeitoPasso(Vector3 p, float direccao)
        {
            if (Random.value > Densidade) return;

            float lado = direccao >= 0f ? 1f : -1f;
            Vector2 velocidade = new Vector2(-lado * Random.Range(0.3f, 0.9f), Random.Range(0.2f, 0.6f));

            FabricaParticulas.Emitir(poeira, p, velocidade, Random.Range(0.3f, 0.55f),
                Random.Range(0.16f, 0.28f), CorPoeira(0.35f), Random.Range(0f, 360f));
        }

        // Disparo do atirador: clarao e faiscas na direccao do tiro.
        private void EfeitoDisparo(Vector3 p, float direccao)
        {
            bool esquerda = direccao < 0f;
            float minimo = esquerda ? 155f : -25f;
            float maximo = esquerda ? 205f : 25f;

            Brilho(p, 0.6f, 0.12f, new Color(1f, 0.85f, 0.5f, 0.5f));
            Rebentar(faiscas, p, 5, 3f, 6f, 0.12f, 0.25f, 0.08f, 0.14f, Dourado, Color.white, minimo, maximo);
            Rebentar(poeira, p, 2, 0.3f, 0.9f, 0.3f, 0.5f, 0.15f, 0.25f,
                new Color(0.6f, 0.6f, 0.6f, 0.45f), new Color(0.4f, 0.4f, 0.4f, 0.35f), minimo, maximo);
        }

        // A bala bate no chao: faiscas e um pouco de terra.
        private void EfeitoImpactoBala(Vector3 p)
        {
            Rebentar(faiscas, p, 6, 2f, 4f, 0.2f, 0.4f, 0.08f, 0.16f, Dourado, AmareloClaro, 40f, 140f);
            Rebentar(poeira, p, 3, 0.4f, 1.2f, 0.4f, 0.7f, 0.2f, 0.35f, CorPoeira(0.5f), CorPoeira(0.35f), 60f, 120f);
        }

        // ---------------------------------------------------------------
        // Ajudas
        // ---------------------------------------------------------------

        private Color CorPoeira(float alfa)
        {
            Color cor = perfil.corPoeira;
            cor.a = alfa;
            return cor;
        }

        // Em cenas com chao molhado (Malanje) a poeira vem acompanhada de gotas.
        private void Salpicos(Vector3 p, int quantidade)
        {
            if (!perfil.chaoMolhado) return;

            Rebentar(faiscas, p, quantidade, 1.2f, 3.2f, 0.3f, 0.6f, 0.06f, 0.12f,
                GotaAgua, Color.white, 35f, 145f);
        }

        private void Brilho(Vector3 p, float tamanho, float vida, Color cor)
        {
            FabricaParticulas.Emitir(brilhos, p, Vector2.zero, vida, tamanho, cor, 0f);
        }

        private void Anel(Vector3 p, float tamanho, float vida, Color cor)
        {
            FabricaParticulas.Emitir(aneis, p, Vector2.zero, vida, tamanho, cor, 0f);
        }

        private static int Contar(int quantidade)
        {
            return Mathf.Max(1, Mathf.RoundToInt(quantidade * Densidade));
        }

        /// <summary>Lanca varias particulas de uma vez, num leque de angulos (graus).</summary>
        private static void Rebentar(ParticleSystem sistema, Vector3 p, int quantidade,
            float velocidadeMinima, float velocidadeMaxima, float vidaMinima, float vidaMaxima,
            float tamanhoMinimo, float tamanhoMaximo, Color corA, Color corB,
            float grausMinimo, float grausMaximo)
        {
            int total = Contar(quantidade);

            for (int i = 0; i < total; i++)
            {
                float radianos = Random.Range(grausMinimo, grausMaximo) * Mathf.Deg2Rad;
                Vector2 velocidade = new Vector2(Mathf.Cos(radianos), Mathf.Sin(radianos))
                    * Random.Range(velocidadeMinima, velocidadeMaxima);

                FabricaParticulas.Emitir(sistema, p, velocidade,
                    Random.Range(vidaMinima, vidaMaxima),
                    Random.Range(tamanhoMinimo, tamanhoMaximo),
                    Color.Lerp(corA, corB, Random.value),
                    Random.Range(0f, 360f));
            }
        }
    }
}
