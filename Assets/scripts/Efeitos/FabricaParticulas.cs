using UnityEngine;

namespace CaminhosDeAngola.Efeitos
{
    /// <summary>
    /// Ferramentas para criar sistemas de particulas por codigo, sem arte
    /// (tal como a nevoa): texturas procedurais, material e configuracao base.
    /// Todos os sistemas usam o shader Sprites/Default, que ja esta incluido
    /// nas builds e funciona no URP 2D.
    /// </summary>
    public static class FabricaParticulas
    {
        public enum Forma { Suave, Faisca, Anel }

        /// <summary>Cria um material com a textura procedural da forma pedida (ou null se faltar o shader).</summary>
        public static Material CriarMaterial(Forma forma)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) return null;

            return new Material(shader)
            {
                name = "Particula_" + forma,
                mainTexture = CriarTextura(forma)
            };
        }

        private static Texture2D CriarTextura(Forma forma)
        {
            const int tamanho = 64;

            Texture2D textura = new Texture2D(tamanho, tamanho, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "Particula_" + forma
            };

            Color32[] pixeis = new Color32[tamanho * tamanho];
            float centro = (tamanho - 1) * 0.5f;

            for (int y = 0; y < tamanho; y++)
            {
                for (int x = 0; x < tamanho; x++)
                {
                    float nx = (x - centro) / centro;
                    float ny = (y - centro) / centro;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    float alfa;

                    switch (forma)
                    {
                        case Forma.Faisca:
                        {
                            // Estrela de 4 pontas com um nucleo suave.
                            float f = Mathf.Sqrt(Mathf.Abs(nx)) + Mathf.Sqrt(Mathf.Abs(ny));
                            float estrela = Mathf.Clamp01(1f - f * f);
                            float nucleo = Mathf.Clamp01(1f - d * 1.6f);
                            alfa = Mathf.Clamp01(Mathf.Max(estrela, nucleo * 0.85f));
                            break;
                        }
                        case Forma.Anel:
                        {
                            float a = Mathf.Clamp01(1f - Mathf.Abs(d - 0.8f) / 0.14f);
                            alfa = a * a * (3f - 2f * a);
                            break;
                        }
                        default:
                        {
                            float a = Mathf.Clamp01(1f - d);
                            alfa = a * a * (3f - 2f * a);
                            break;
                        }
                    }

                    pixeis[y * tamanho + x] = new Color(1f, 1f, 1f, alfa);
                }
            }

            textura.SetPixels32(pixeis);
            textura.Apply();
            return textura;
        }

        /// <summary>Degrade so de transparencia (a cor vem da cor inicial de cada particula).</summary>
        public static Gradient Degrade(float alfaInicial, float alfaPico, float tempoPico, float alfaFinal)
        {
            tempoPico = Mathf.Clamp(tempoPico, 0.02f, 0.98f);

            Gradient degrade = new Gradient();
            degrade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(alfaInicial, 0f),
                    new GradientAlphaKey(alfaPico, tempoPico),
                    new GradientAlphaKey(alfaFinal, 1f)
                });
            return degrade;
        }

        /// <summary>Curva suave inicio -> meio -> fim (usada para o tamanho ao longo da vida).</summary>
        public static AnimationCurve Curva(float inicio, float meio, float fim, float tempoMeio)
        {
            tempoMeio = Mathf.Clamp(tempoMeio, 0.05f, 0.95f);

            AnimationCurve curva = new AnimationCurve(
                new Keyframe(0f, inicio),
                new Keyframe(tempoMeio, meio),
                new Keyframe(1f, fim));

            for (int i = 0; i < curva.length; i++) curva.SmoothTangents(i, 0f);
            return curva;
        }

        /// <summary>
        /// Cria um sistema de particulas "de rajada": sem emissao propria, as particulas
        /// sao lancadas por codigo com <see cref="Emitir"/>. Simulacao em espaco do mundo.
        /// </summary>
        /// <param name="desacelerar">As particulas abrandam suavemente (poeira, brilhos, aneis).</param>
        public static ParticleSystem CriarSistema(
            Transform pai, string nome, Material material, int maximo, float gravidade,
            AnimationCurve tamanhoNaVida, Gradient transparenciaNaVida,
            bool desacelerar, float ruido, int ordem)
        {
            GameObject objecto = new GameObject(nome);
            objecto.transform.SetParent(pai, false);

            ParticleSystem sistema = objecto.AddComponent<ParticleSystem>();
            sistema.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule principal = sistema.main;
            principal.loop = true;
            principal.playOnAwake = false;
            principal.simulationSpace = ParticleSystemSimulationSpace.World;
            principal.startLifetime = 1f;
            principal.startSpeed = 0f;
            principal.startSize = 0.3f;
            principal.startColor = Color.white;
            principal.gravityModifier = gravidade;
            principal.maxParticles = maximo;

            ParticleSystem.EmissionModule emissao = sistema.emission;
            emissao.enabled = false;

            ParticleSystem.ShapeModule forma = sistema.shape;
            forma.enabled = false;

            ParticleSystem.ColorOverLifetimeModule cor = sistema.colorOverLifetime;
            cor.enabled = true;
            cor.color = new ParticleSystem.MinMaxGradient(transparenciaNaVida);

            ParticleSystem.SizeOverLifetimeModule tamanho = sistema.sizeOverLifetime;
            tamanho.enabled = true;
            tamanho.size = new ParticleSystem.MinMaxCurve(1f, tamanhoNaVida);

            if (desacelerar)
            {
                ParticleSystem.VelocityOverLifetimeModule velocidade = sistema.velocityOverLifetime;
                velocidade.enabled = true;
                velocidade.space = ParticleSystemSimulationSpace.Local;
                velocidade.x = 0f;
                velocidade.y = 0f;
                velocidade.z = 0f;
                velocidade.speedModifier = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.06f));
            }

            if (ruido > 0f)
            {
                ParticleSystem.NoiseModule turbulencia = sistema.noise;
                turbulencia.enabled = true;
                turbulencia.strength = ruido;
                turbulencia.frequency = 0.45f;
                turbulencia.scrollSpeed = 0.35f;
                turbulencia.damping = true;
                turbulencia.quality = ParticleSystemNoiseQuality.Low;
            }

            ParticleSystemRenderer desenho = objecto.GetComponent<ParticleSystemRenderer>();
            desenho.sharedMaterial = material;
            desenho.renderMode = ParticleSystemRenderMode.Billboard;
            desenho.sortingOrder = ordem;
            desenho.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            desenho.receiveShadows = false;

            sistema.Play();
            return sistema;
        }

        /// <summary>Lanca uma particula com posicao, velocidade, vida, tamanho e cor proprios.</summary>
        public static void Emitir(ParticleSystem sistema, Vector3 posicao, Vector2 velocidade,
            float vida, float tamanho, Color cor, float rotacao)
        {
            ParticleSystem.EmitParams parametros = new ParticleSystem.EmitParams();
            parametros.position = posicao;
            parametros.velocity = new Vector3(velocidade.x, velocidade.y, 0f);
            parametros.startLifetime = vida;
            parametros.startSize = tamanho;
            parametros.startColor = cor;
            parametros.rotation = rotacao;
            sistema.Emit(parametros, 1);
        }
    }
}
