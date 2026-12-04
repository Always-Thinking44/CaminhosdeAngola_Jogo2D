using UnityEngine;
using CaminhosDeAngola.Interface;

namespace CaminhosDeAngola.Jogo
{
    /// <summary>
    /// Zona invisivel no fim do nivel. Quando o jogador a toca, avisa o
    /// FimDeNivel, que decide se o nivel foi concluido ou se tem de se repetir.
    /// Tambem coloca no proprio sitio o mastro com a bandeira de Angola
    /// (Assets/Resources/BANDEIRANGOOLA.png), para marcar o fim do percurso.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class ZonaFimNivel : MonoBehaviour
    {
        [Tooltip("Opcional: se vazio, procura o FimDeNivel da cena.")]
        [SerializeField] private FimDeNivel fimDeNivel;

        [Header("Mastro no fim do percurso")]
        [Tooltip("Cria um mastro com a bandeira de Angola nesta zona.")]
        [SerializeField] private bool criarMastro = true;
        [SerializeField, Min(1f)] private float alturaMastro = 3.2f;
        [SerializeField, Range(0.2f, 2f)] private float escalaBandeira = 0.8f;
        [SerializeField] private int ordemDesenho = 120;

        private const string CaminhoBandeira = "BANDEIRANGOOLA";
        private const float AlturaArteMastro = 3.2f;

        private static Sprite spriteMastro;

        private void Reset()
        {
            GetComponent<BoxCollider2D>().isTrigger = true;
        }

        private void Awake()
        {
            if (fimDeNivel == null) fimDeNivel = FindAnyObjectByType<FimDeNivel>();
        }

        private void Start()
        {
            if (criarMastro) CriarMastro();
        }

        private void OnTriggerEnter2D(Collider2D outro)
        {
            if (!outro.CompareTag("Player")) return;
            if (fimDeNivel != null) fimDeNivel.Concluir();
        }

        private void OnDrawGizmos()
        {
            BoxCollider2D caixa = GetComponent<BoxCollider2D>();
            if (caixa == null) return;

            Gizmos.color = new Color(0.2f, 1f, 0.4f, 0.8f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(caixa.offset, caixa.size);
        }

        // ---------------------------------------------------------------
        // Mastro da bandeira
        // ---------------------------------------------------------------

        private void CriarMastro()
        {
            Sprite bandeira = CarregarBandeira();
            if (bandeira == null)
            {
                Debug.LogWarning("ZonaFimNivel: nao encontrei 'BANDEIRANGOOLA' em Assets/Resources.", this);
                return;
            }

            GameObject mastro = new GameObject("MastroBandeiraAngola");
            mastro.transform.SetParent(transform, true);
            mastro.transform.position = new Vector3(transform.position.x, ObterYDoChao(), 0f);

            SpriteRenderer haste = mastro.AddComponent<SpriteRenderer>();
            haste.sprite = SpriteDoMastro();
            haste.sortingOrder = ordemDesenho;
            haste.transform.localScale = new Vector3(1f, alturaMastro / AlturaArteMastro, 1f);

            GameObject pano = new GameObject("BANDEIRANGOOLA");
            pano.transform.SetParent(mastro.transform, false);

            // Sprite.pivot vem em PIXELS, nao em 0..1. Normalizar pelo rect da
            // sprite para que a bandeira fique no sitio certo tanto com pivot
            // no canto como com pivot no centro.
            Vector2 tamanho = bandeira.bounds.size;
            Vector2 rect = bandeira.rect.size;
            float pivotX = rect.x > 0f ? bandeira.pivot.x / rect.x : 0f;
            float pivotY = rect.y > 0f ? bandeira.pivot.y / rect.y : 0f;
            float escala = escalaBandeira;

            pano.transform.localPosition = new Vector3(
                0.06f + pivotX * tamanho.x * escala,
                alturaMastro - 0.15f - (1f - pivotY) * tamanho.y * escala,
                0f);
            pano.transform.localScale = Vector3.one * escala;

            SpriteRenderer panoRenderer = pano.AddComponent<SpriteRenderer>();
            panoRenderer.sprite = bandeira;
            panoRenderer.sortingOrder = ordemDesenho + 1;

            Debug.Log(
                $"ZonaFimNivel: mastro e BANDEIRANGOOLA criados em {mastro.transform.position} " +
                $"(sprite '{bandeira.name}', pivot {bandeira.pivot}, tamanho {tamanho}).", this);
        }

        private static Sprite CarregarBandeira()
        {
            // A imagem esta em modo Sprite multiplo, por isso LoadAll primeiro.
            Sprite[] sprites = Resources.LoadAll<Sprite>(CaminhoBandeira);
            if (sprites != null && sprites.Length > 0) return sprites[0];

            Sprite simples = Resources.Load<Sprite>(CaminhoBandeira);
            if (simples != null) return simples;

            // Ultimo recurso: criar a sprite a partir da textura importada.
            Texture2D textura = Resources.Load<Texture2D>(CaminhoBandeira);
            if (textura == null) return null;

            Sprite criada = UnityEngine.Sprite.Create(
                textura,
                new Rect(0f, 0f, textura.width, textura.height),
                new Vector2(0f, 0f),
                100f);
            criada.name = "BANDEIRANGOOLA";
            return criada;
        }

        /// <summary>Altura da superficie do chao (camada "Chao" abaixo da zona).</summary>
        private float ObterYDoChao()
        {
            int camadaChao = LayerMask.NameToLayer("Chao");
            if (camadaChao < 0) return transform.position.y - 3.5f;

            RaycastHit2D[] toques = Physics2D.RaycastAll(
                (Vector2)transform.position, Vector2.down, 10f, 1 << camadaChao);

            float distancia = float.PositiveInfinity;
            foreach (RaycastHit2D toque in toques)
            {
                if (toque.collider != null && toque.distance < distancia)
                    distancia = toque.distance;
            }

            return float.IsPositiveInfinity(distancia)
                ? transform.position.y - 3.5f
                : transform.position.y - distancia;
        }

        /// <summary>Haste de madeira com base de pedra e bola de ouro, em pixel art.</summary>
        private static Sprite SpriteDoMastro()
        {
            if (spriteMastro != null) return spriteMastro;

            const int largura = 16;
            const int altura = 320;
            Color32 transparente = new Color32(0, 0, 0, 0);
            Color32 contorno = new Color32(31, 27, 22, 255);
            Color32 madeira = new Color32(104, 70, 42, 255);
            Color32 brilho = new Color32(156, 112, 70, 255);
            Color32 pedra = new Color32(112, 104, 94, 255);
            Color32 pedraClara = new Color32(150, 140, 125, 255);
            Color32 ouro = new Color32(255, 203, 0, 255);
            Color32 ouroEscuro = new Color32(180, 128, 0, 255);

            Color32[] pixels = new Color32[largura * altura];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = transparente;

            // Base de pedra, mais larga em baixo.
            for (int y = 0; y < 18; y++)
            {
                int metade = 7 - Mathf.RoundToInt(y * 3f / 18f);
                for (int x = 8 - metade; x <= 8 + metade; x++)
                {
                    pixels[y * largura + x] =
                        (x == 8 - metade || x == 8 + metade || y == 0) ? contorno
                        : (y >= 14 ? pedraClara : pedra);
                }
            }

            // Haste de madeira com um lado mais claro.
            for (int y = 14; y < 302; y++)
            {
                for (int x = 4; x <= 11; x++)
                {
                    pixels[y * largura + x] =
                        (x == 4 || x == 11) ? contorno : (x == 5 ? brilho : madeira);
                }
            }

            // Bola de ouro no topo.
            for (int y = 296; y < altura; y++)
            {
                for (int x = 0; x < largura; x++)
                {
                    float dx = x + 0.5f - 8f;
                    float dy = y + 0.5f - 307f;
                    float distancia = Mathf.Sqrt(dx * dx + dy * dy);
                    if (distancia <= 7.5f)
                        pixels[y * largura + x] =
                            distancia >= 5.5f ? contorno : (dx < 0f ? ouro : ouroEscuro);
                }
            }

            Texture2D textura = new Texture2D(largura, altura, TextureFormat.RGBA32, false);
            textura.name = "mastro_bandeira";
            textura.filterMode = FilterMode.Point;
            textura.wrapMode = TextureWrapMode.Clamp;
            textura.SetPixels32(pixels);
            textura.Apply();

            spriteMastro = UnityEngine.Sprite.Create(
                textura, new Rect(0f, 0f, largura, altura), new Vector2(0.5f, 0f), 100f);
            spriteMastro.name = "mastro_bandeira";
            return spriteMastro;
        }
    }
}
