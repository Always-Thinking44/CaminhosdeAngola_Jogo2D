using UnityEngine;

namespace CaminhosDeAngola.Efeitos
{
    /// <summary>
    /// Poeira do jogador: levanta po ao saltar, ao aterrar (mais forte quanto
    /// mais alta foi a queda) e ao correr (um rasto leve atras dos pes).
    /// So observa o jogador, nao altera o movimento. E acrescentado
    /// automaticamente ao objecto com a tag Player pelo GerenciadorEfeitos.
    /// A cor da poeira vem do perfil da cena (terra vermelha em Luanda,
    /// pedra na Huila, salpicos de agua em Malanje...).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D))]
    public class EfeitosJogador : MonoBehaviour
    {
        [Header("Passos")]
        [Tooltip("Distancia percorrida entre cada nuvem de poeira ao correr.")]
        [SerializeField, Min(0.1f)] private float distanciaPasso = 0.9f;
        [Tooltip("Abaixo desta velocidade horizontal nao ha poeira.")]
        [SerializeField, Min(0f)] private float velocidadeMinimaPasso = 1.5f;

        [Header("Aterragem")]
        [Tooltip("Velocidade de queda minima para haver poeira ao aterrar.")]
        [SerializeField, Min(0f)] private float quedaMinima = 4f;
        [Tooltip("Velocidade de queda a partir da qual a poeira e a maxima.")]
        [SerializeField, Min(0.1f)] private float quedaMaxima = 16f;

        private Rigidbody2D corpo;
        private BoxCollider2D colisor;
        private SpriteRenderer desenho;
        private Jogador.ControladorJogador controlador;

        private int camadasChao;
        private bool estavaNoChao;
        private float quedaRegistada;
        private float acumuladoPasso;
        private Vector2 ultimaPosicao;

        private void Awake()
        {
            corpo = GetComponent<Rigidbody2D>();
            colisor = GetComponent<BoxCollider2D>();
            desenho = GetComponent<SpriteRenderer>();
            controlador = GetComponent<Jogador.ControladorJogador>();
            camadasChao = LayerMask.GetMask("Chao", "Plataforma");
        }

        private void Start()
        {
            ultimaPosicao = corpo.position;
            estavaNoChao = LerChao();

            if (desenho != null && GerenciadorEfeitos.Instancia != null)
                GerenciadorEfeitos.Instancia.SincronizarCamadas(desenho);
        }

        private void FixedUpdate()
        {
            Vector2 posicao = corpo.position;
            bool noChao = LerChao();

            // Teletransporte (respawn): esquece o estado para nao haver poeira falsa.
            if ((posicao - ultimaPosicao).sqrMagnitude > 9f)
            {
                quedaRegistada = 0f;
                acumuladoPasso = 0f;
                estavaNoChao = noChao;
                ultimaPosicao = posicao;
                return;
            }

            ultimaPosicao = posicao;

            Vector2 velocidade = corpo.linearVelocity;

            // No ar guarda a velocidade de queda mais forte (ao tocar no chao a fisica ja a anulou).
            if (!noChao) quedaRegistada = Mathf.Min(quedaRegistada, velocidade.y);

            if (estavaNoChao && !noChao && velocidade.y > 2f)
                GerenciadorEfeitos.Tocar(Efeito.Salto, Pes());

            if (!estavaNoChao && noChao)
            {
                float queda = -quedaRegistada;
                if (queda >= quedaMinima)
                {
                    float forca = Mathf.InverseLerp(quedaMinima, quedaMaxima, queda);
                    GerenciadorEfeitos.Tocar(Efeito.Aterragem, Pes(), forca);
                }

                quedaRegistada = 0f;
            }

            if (noChao && Mathf.Abs(velocidade.x) > velocidadeMinimaPasso)
            {
                acumuladoPasso += Mathf.Abs(velocidade.x) * Time.fixedDeltaTime;
                if (acumuladoPasso >= distanciaPasso)
                {
                    acumuladoPasso = 0f;
                    GerenciadorEfeitos.Tocar(Efeito.Passo, Pes(), 1f, Mathf.Sign(velocidade.x));
                }
            }
            else
            {
                acumuladoPasso = 0f;
            }

            estavaNoChao = noChao;
        }

        private bool LerChao()
        {
            if (controlador != null) return controlador.NoChao;
            if (colisor == null || camadasChao == 0) return false;

            Vector2 pes = new Vector2(colisor.bounds.center.x, colisor.bounds.min.y);
            return Physics2D.OverlapCircle(pes, 0.12f, camadasChao) != null;
        }

        private Vector3 Pes()
        {
            if (colisor != null)
                return new Vector3(colisor.bounds.center.x, colisor.bounds.min.y + 0.05f, 0f);

            return transform.position;
        }
    }
}
