using UnityEngine;
using System;

public class ResourceManager : MonoBehaviour
{
    public static ResourceManager Instance { get; private set; }

    [Header("Resources")]
    public int drewno = 50;
    public int kamien = 30;
    public int zboze = 20;
    public int chleb = 0;
    public int jagody = 0;
    public int piwo = 0;

    public event Action OnResourceChanged;

    void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    public void AddResource(string resourceType, int amount)
    {
        switch (resourceType.ToLower())
        {
            case "drewno": drewno += amount; break;
            case "kamien": kamien += amount; break;
            case "zboze": zboze += amount; break;
            case "chleb": chleb += amount; break;
            case "jagody": jagody += amount; break;
            case "piwo": piwo += amount; break;
        }

        OnResourceChanged?.Invoke();
        Debug.Log($"+{amount} {resourceType}");
    }

    public bool RemoveResource(string resourceType, int amount)
    {
        int current = GetResourceAmount(resourceType);

        if (current < amount)
            return false;

        switch (resourceType.ToLower())
        {
            case "drewno": drewno -= amount; break;
            case "kamien": kamien -= amount; break;
            case "zboze": zboze -= amount; break;
            case "chleb": chleb -= amount; break;
            case "jagody": jagody -= amount; break;
            case "piwo": piwo -= amount; break;
        }

        OnResourceChanged?.Invoke();
        return true;
    }

    public int GetResourceAmount(string resourceType)
    {
        switch (resourceType.ToLower())
        {
            case "drewno": return drewno;
            case "kamien": return kamien;
            case "zboze": return zboze;
            case "chleb": return chleb;
            case "jagody": return jagody;
            case "piwo": return piwo;
            default: return 0;
        }
    }

    /// <summary>P5: ustaw startowe zasoby ze scenariusza (nadpisuje wartosci) + odswiez HUD (OnResourceChanged).</summary>
    public void SetStartingResources(int wood, int stone, int grain, int bread)
    {
        drewno = wood;
        kamien = stone;
        zboze = grain;
        chleb = bread;
        OnResourceChanged?.Invoke();
        Debug.Log($"Zasoby startowe scenariusza: drewno={wood}, kamien={stone}, zboze={grain}, chleb={bread}");
    }

    /// <summary>P6: przywroc WSZYSTKIE zasoby z zapisu (nadpisuje wartosci) + odswiez HUD.</summary>
    public void RestoreAll(int d, int k, int z, int c, int j, int p)
    {
        drewno = d; kamien = k; zboze = z; chleb = c; jagody = j; piwo = p;
        OnResourceChanged?.Invoke();
        Debug.Log($"Zasoby wczytane: drewno={d}, kamien={k}, zboze={z}, chleb={c}, jagody={j}, piwo={p}");
    }
}