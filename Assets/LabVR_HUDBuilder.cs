using UnityEngine;

/// <summary>
/// Desativado — Projeto migrado integralmente para o COSMOS VR (Sandbox de Astronomia & Astrofísica N-Corpos).
/// Remove automaticamente qualquer elemento legado caso ainda exista na cena.
/// </summary>
public class LabVR_HUDBuilder : MonoBehaviour
{
    private void Awake()
    {
        PurgeAllLegacyStructures();
        Destroy(this);
    }

    public static void PurgeAllLegacyStructures()
    {
        string[] obsoleteNames = {
            "Campo_Batalha_Tatico",
            "Esquadrao_Soldados_Inimigos",
            "Bancada_Arsenal_Militar",
            "Catalogo_Arsenal_Holografico",
            "Visor_Tatico_Militar",
            "arma3d",
            "Weapon_FPS_Mount",
            "Plane",
            "PainelEsquerdo_Controles",
            "PainelDireito_Resultados",
            "Banner_Parede_Fundo",
            "Banner_Setor_B",
            "Banner_Zona_De_Guerra",
            "Estrutura_Fundo_Banner",
            "Torre_Observacao_Militar",
            "Bandeira_Caveira",
            "Coberturas_Taticas",
            "Zona_Combate_Tatico",
            "Combatentes",
            "Canvas_HUD",
            "Visor_HUD",
            "Card_Resultados",
            "Card_Ambiente",
            "Radar",
            "Painel_Equacoes",
            "Painel_Grafico",
            "Chao_Arena",
            "Barreiras_Balisticas_Ensaio",
            "Regua_Vertical_Altura",
            "Painel_Cientifico_Topo_Fundo",
            "Baia_De_Disparo_Jogador"
        };

        for (int i = 0; i < obsoleteNames.Length; i++)
        {
            GameObject obj = GameObject.Find(obsoleteNames[i]);
            if (obj != null)
            {
                if (Application.isPlaying) Destroy(obj);
                else DestroyImmediate(obj);
            }
        }
    }
}
