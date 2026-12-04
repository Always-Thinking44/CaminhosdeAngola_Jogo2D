using UnityEngine;

namespace CaminhosDeAngola.Efeitos
{
    /// <summary>
    /// Particulas do ambiente de cada nivel. Segue a camara (por isso e leve:
    /// so existem particulas onde o jogador ve), adapta-se ao perfil da cena
    /// (<see cref="PerfilContexto"/>), tem um vento que sopra em rajadas suaves
    /// e reage ao Esquecimento: quando a nevoa se aproxima, o ambiente fica
    /// mais denso, mais cinzento e e empurrado para a frente.
    /// Duas camadas: "motes" (pequenos, mais rapidos) e "bruma" (grande e lenta,
    /// para dar profundidade).
    /// </summary>
    public class AmbienteVivo : MonoBehaviour
    {
        private static readonly Color CorNevoa = new Color(0.72f, 0.74f, 0.82f, 1f);

        private ParticleSystem motes;
        private ParticleSystem bruma;

        private PerfilContexto perfil;
        private Transform jogador;
        private Jogo.Nevoa nevoa;
        private Camera camara;

        private Vector2 caixa = new Vector2(26f, 15f);
        private float perigo;
        private float perigoAplicado = -1f;
        private float tempoVento;
        private bool precisaPreencher;

        /// <summary>Cria as duas camadas (uma so vez).</summary>
        public void Iniciar(Material material, int ordem)
        {
            motes = FabricaParticulas.CriarSistema(
                transform, "Motes", material, 400, 0f,
                FabricaParticulas.Curva(0.4f, 1f, 0.35f, 0.4f),
                FabricaParticulas.Degrade(0f, 1f, 0.2f, 0f),
                false, 0.3f, ordem);

            bruma = FabricaParticulas.CriarSistema(
                transform, "Bruma", material, 120, 0f,
                FabricaParticulas.Curva(0.8f, 1f, 1.25f, 0.5f),
                FabricaParticulas.Degrade(0f, 1f, 0.4f, 0f),
                false, 0.15f, ordem - 1);

            PrepararCamada(motes);
            PrepararCamada(bruma);
        }

        /// <summary>Define o perfil da cena. Chamado pelo GerenciadorEfeitos a cada cena nova.</summary>
        public void Aplicar(PerfilContexto novo, Transform alvoJogador, Jogo.Nevoa nevoaDaCena)
        {
            perfil = novo;
            jogador = alvoJogador;
            nevoa = nevoaDaCena;
            camara = null;
            perigo = 0f;
            perigoAplicado = -1f;

            if (perfil == null)
            {
                ConfigurarCamada(motes, false, Color.white, Color.white, Vector2.one, Vector2.one, 0f, 0f);
                ConfigurarCamada(bruma, false, Color.white, Color.white, Vector2.one, Vector2.one, 0f, 0f);
                return;
            }

            ConfigurarCamada(motes, perfil.temMotes, perfil.motesCorA, perfil.motesCorB,
                perfil.motesTamanho, perfil.motesVida, perfil.motesGravidade, perfil.motesRuido);

            ConfigurarCamada(bruma, perfil.temBruma, perfil.brumaCor, perfil.brumaCor,
                perfil.brumaTamanho, perfil.brumaVida, perfil.brumaGravidade, 0.15f);

            precisaPreencher = true;
        }

        private void LateUpdate()
        {
            if (perfil == null || (!perfil.temMotes && !perfil.temBruma)) return;

            if (camara == null)
            {
                camara = Camera.main;
                if (camara == null) return;
            }

            AtualizarCaixa();
            AtualizarPerigo(Time.deltaTime);
            AtualizarVento();
            AtualizarCores();
            AtualizarEmissao();

            if (precisaPreencher) PreencherInicial();
        }

        // ---------------------------------------------------------------
        // Camara: a zona de emissao acompanha o ecra, com uma margem.
        // ---------------------------------------------------------------

        private void AtualizarCaixa()
        {
            float meiaAltura = camara.orthographic ? camara.orthographicSize : 6f;
            float meiaLargura = meiaAltura * camara.aspect;
            Vector2 nova = new Vector2(meiaLargura * 2f * 1.3f, meiaAltura * 2f * 1.2f);

            Vector3 centro = camara.transform.position;
            transform.position = new Vector3(centro.x, centro.y, 0f);

            if ((nova - caixa).sqrMagnitude > 0.01f)
            {
                caixa = nova;
                AplicarCaixa(motes);
                AplicarCaixa(bruma);
            }
        }

        private void AplicarCaixa(ParticleSystem sistema)
        {
            ParticleSystem.ShapeModule forma = sistema.shape;
            forma.scale = new Vector3(caixa.x, caixa.y, 0.1f);
        }

        // ---------------------------------------------------------------
        // Esquecimento: quanto mais perto a nevoa, mais "perigo" no ar.
        // ---------------------------------------------------------------

        private void AtualizarPerigo(float dt)
        {
            float alvo = 0f;

            if (nevoa != null && jogador != null && perfil.reaccaoNevoa > 0f
                && nevoa.isActiveAndEnabled && !nevoa.Dissipada)
            {
                float distancia = jogador.position.x - nevoa.Frente;
                alvo = Mathf.InverseLerp(14f, 3f, distancia) * perfil.reaccaoNevoa;
            }

            // Aproximacao exponencial: a transicao e sempre suave e independente do frame rate.
            perigo = Mathf.Lerp(perigo, alvo, 1f - Mathf.Exp(-1.5f * dt));
        }

        // ---------------------------------------------------------------
        // Vento: rajadas suaves (ruido de Perlin) partilhadas por todas as
        // particulas, para o ambiente se mover como um so.
        // ---------------------------------------------------------------

        private void AtualizarVento()
        {
            tempoVento += Time.deltaTime * 0.12f;

            float r1 = Mathf.PerlinNoise(tempoVento, 0.17f) * 2f - 1f;
            float r2 = Mathf.PerlinNoise(0.53f, tempoVento * 1.4f) * 2f - 1f;

            Vector2 vento = perfil.vento + new Vector2(r1 * perfil.rajada, r2 * perfil.rajada * 0.3f);
            vento.x += perigo * 2.5f;   // o Esquecimento empurra tudo para a frente

            DefinirVento(motes, vento);
            DefinirVento(bruma, vento * 0.55f);   // a bruma e mais lenta: da profundidade
        }

        private static void DefinirVento(ParticleSystem sistema, Vector2 vento)
        {
            ParticleSystem.VelocityOverLifetimeModule velocidade = sistema.velocityOverLifetime;
            velocidade.x = vento.x;
            velocidade.y = vento.y;
        }

        // ---------------------------------------------------------------
        // Cor: com a nevoa perto, o ambiente vai ficando cinzento-lilas.
        // ---------------------------------------------------------------

        private void AtualizarCores()
        {
            if (Mathf.Abs(perigo - perigoAplicado) < 0.02f) return;
            perigoAplicado = perigo;

            if (perfil.temMotes)
                AplicarCor(motes, Misturar(perfil.motesCorA), Misturar(perfil.motesCorB));

            if (perfil.temBruma)
                AplicarCor(bruma, Misturar(perfil.brumaCor), Misturar(perfil.brumaCor));
        }

        private Color Misturar(Color cor)
        {
            Color mistura = Color.Lerp(cor, CorNevoa, perigo * 0.75f);
            mistura.a = Mathf.Clamp01(cor.a * (1f + perigo * 0.6f));
            return mistura;
        }

        private static void AplicarCor(ParticleSystem sistema, Color a, Color b)
        {
            ParticleSystem.MainModule principal = sistema.main;
            principal.startColor = new ParticleSystem.MinMaxGradient(a, b);
        }

        // ---------------------------------------------------------------
        // Emissao: a densidade e por area, por isso adapta-se a qualquer
        // resolucao, zoom da camara e ao nivel de detalhe escolhido.
        // ---------------------------------------------------------------

        private void AtualizarEmissao()
        {
            float area = caixa.x * caixa.y;
            float detalhe = GerenciadorEfeitos.Densidade;

            if (perfil.temMotes)
                DefinirTaxa(motes, perfil.motesDensidade * (1f + perigo * 1.3f) * detalhe, perfil.motesVida, area);

            if (perfil.temBruma)
                DefinirTaxa(bruma, perfil.brumaDensidade * (1f + perigo * 0.6f) * detalhe, perfil.brumaVida, area);
        }

        private static void DefinirTaxa(ParticleSystem sistema, float densidade, Vector2 vida, float area)
        {
            float vivas = densidade * area / 100f;
            float vidaMedia = Mathf.Max(0.1f, (vida.x + vida.y) * 0.5f);

            ParticleSystem.EmissionModule emissao = sistema.emission;
            emissao.rateOverTime = vivas / vidaMedia;
        }

        // Ao entrar numa cena o ecra ja tem ambiente (senao encheria devagar).
        private void PreencherInicial()
        {
            precisaPreencher = false;

            if (perfil.temMotes) Preencher(motes, perfil.motesDensidade);
            if (perfil.temBruma) Preencher(bruma, perfil.brumaDensidade);
        }

        private void Preencher(ParticleSystem sistema, float densidade)
        {
            int total = Mathf.RoundToInt(densidade * caixa.x * caixa.y / 100f * GerenciadorEfeitos.Densidade * 0.7f);
            Vector3 centro = transform.position;

            for (int i = 0; i < total; i++)
            {
                ParticleSystem.EmitParams parametros = new ParticleSystem.EmitParams();
                parametros.position = centro + new Vector3(
                    Random.Range(-caixa.x * 0.5f, caixa.x * 0.5f),
                    Random.Range(-caixa.y * 0.5f, caixa.y * 0.5f),
                    0f);
                sistema.Emit(parametros, 1);
            }
        }

        // ---------------------------------------------------------------
        // Configuracao das camadas
        // ---------------------------------------------------------------

        private void PrepararCamada(ParticleSystem sistema)
        {
            ParticleSystem.ShapeModule forma = sistema.shape;
            forma.enabled = true;
            forma.shapeType = ParticleSystemShapeType.Box;
            forma.scale = new Vector3(caixa.x, caixa.y, 0.1f);

            ParticleSystem.VelocityOverLifetimeModule velocidade = sistema.velocityOverLifetime;
            velocidade.enabled = true;
            velocidade.space = ParticleSystemSimulationSpace.World;
            velocidade.x = 0f;
            velocidade.y = 0f;
            velocidade.z = 0f;

            ParticleSystem.EmissionModule emissao = sistema.emission;
            emissao.enabled = false;
        }

        private static void ConfigurarCamada(ParticleSystem sistema, bool activa, Color a, Color b,
            Vector2 tamanho, Vector2 vida, float gravidade, float ruido)
        {
            sistema.Clear();

            ParticleSystem.EmissionModule emissao = sistema.emission;
            emissao.enabled = activa;
            if (!activa) return;

            ParticleSystem.MainModule principal = sistema.main;
            principal.startLifetime = new ParticleSystem.MinMaxCurve(vida.x, vida.y);
            principal.startSize = new ParticleSystem.MinMaxCurve(tamanho.x, tamanho.y);
            principal.startColor = new ParticleSystem.MinMaxGradient(a, b);
            principal.gravityModifier = gravidade;

            ParticleSystem.NoiseModule turbulencia = sistema.noise;
            turbulencia.strength = ruido;
        }
    }
}
