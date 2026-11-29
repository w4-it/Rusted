using System.Collections.Generic;
using UnityEngine;

public class Jung1_NpcRandomSpwan : MonoBehaviour
{
    [Header("스폰 설정")]
    public GameObject[] npcPrefab;
    [SerializeField]
    public int spawnCount = 5;         // 스폰할 NPC 수
    [SerializeField]
    public float minDistance = 1.5f;   // NPC 간 최소 유지 거리

    [Header("고정 Y 구역 범위")]
    [SerializeField]
    public float minX = -10f;
    [SerializeField]
    public float maxX = 10f;
    [SerializeField]
    public float fixedY = 0f;          // 고정할 Y축 좌표

    void Start()
    {
        SpawnNPCs();
    }

    public void SpawnNPCs()
    {
        List<Vector2> spawnPositions = CalculateSpawnPositions();

        int wait = 0;
        int boing = -1;

        foreach (Vector2 pos in spawnPositions)
        {   
            int i = Random.Range(0, 6);


            if(i == boing) wait++;
            else wait = 0;
            
            if(wait >= 2)
            {
                wait = 0;
                while(i == boing)
                {
                    i = Random.Range(0, 6);
                }
            }

            Instantiate(npcPrefab[i], pos, Quaternion.identity);
            boing = i;
        }
    }

    // 여유 공간 정렬 배분 알고리즘
    private List<Vector2> CalculateSpawnPositions()
    {
        List<Vector2> results = new List<Vector2>();
        if (spawnCount <= 0) return results;

        float totalLength = maxX - minX;
        float requiredSpacing = (spawnCount - 1) * minDistance;

        // 예외 처리: 구역 길이보다 요구하는 최소 간격 합이 더 클 경우 최대 가능 인원으로 자동 조정
        int actualCount = spawnCount;
        if (requiredSpacing > totalLength)
        {
            actualCount = Mathf.FloorToInt(totalLength / minDistance) + 1;
            requiredSpacing = (actualCount - 1) * minDistance;
            Debug.LogWarning($"구역이 좁아 스폰 인원이 {actualCount}명으로 자동 조정되었습니다.");
        }

        // 1. 최소 간격을 제외한 순수 여유 공간 계산
        float freeSpace = totalLength - requiredSpacing;

        // 2. 여유 공간 내에서 무작위 오프셋 추출 후 정렬
        List<float> randomOffsets = new List<float>(actualCount);
        for (int i = 0; i < actualCount; i++)
        {
            randomOffsets.Add(Random.Range(0f, freeSpace));
        }
        randomOffsets.Sort();

        // 3. 정렬된 위치에 누적 최소 거리를 더해 최종 좌표 확정
        for (int i = 0; i < actualCount; i++)
        {
            float finalX = minX + randomOffsets[i] + (i * minDistance);
            results.Add(new Vector2(finalX, fixedY));
        }

        return results;
    }

    // 유니티 에디터 Scene 뷰에서 스폰 구역 선을 녹색으로 표시
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Vector3 startPoint = new Vector3(minX, fixedY, 0f);
        Vector3 endPoint = new Vector3(maxX, fixedY, 0f);
        Gizmos.DrawLine(startPoint, endPoint);
        Gizmos.DrawSphere(startPoint, 0.2f);
        Gizmos.DrawSphere(endPoint, 0.2f);
    }





    
}
