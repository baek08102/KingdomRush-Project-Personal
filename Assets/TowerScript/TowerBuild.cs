
using Mono.Cecil;
using UnityEngine;

public class TowerBuildSpot : MonoBehaviour
{
    [Header("타워 프리팹")]
    [SerializeField] private GameObject arrowPrefab;
    [SerializeField] private GameObject magicPrefab;
    [SerializeField] private GameObject bombPrefab;
    [SerializeField] private GameObject guardPrefab;

    [Header("건설 위치")]
    [SerializeField] private Transform buildPoint;

    private GameObject currentTower;

    public void BuildTower(TowerType towerType)
    {
        // 이미 타워가 있다면 건설 불가능
        if (currentTower != null)
        {
            Debug.Log("이미 타워가 건설되어 있습니다.");
            return;
        }

        GameObject selectedPrefab = null;

        switch (towerType)
        {
            case TowerType.Arrow:
                selectedPrefab = arrowPrefab;
                break;

            case TowerType.Magic:
                selectedPrefab = magicPrefab;
                break;

            case TowerType.Bomb:
                selectedPrefab = bombPrefab;
                break;

            case TowerType.Barracks:
                selectedPrefab = guardPrefab;
                break;
        }

        if (selectedPrefab == null || buildPoint == null)
        {
            Debug.LogWarning("타워 프리팹 또는 건설 위치가 없습니다.");
            return;
        }
        currentTower = Instantiate(
            selectedPrefab,
            buildPoint,
            false
        );

        currentTower.transform.localPosition = Vector3.zero;
    }

    // 이번 단계에서 화살 타워만 테스트
    [ContextMenu("Test Build Arrow")]
    private void TestBuildArrow()
    {
        BuildTower(TowerType.Arrow);
    }
}
