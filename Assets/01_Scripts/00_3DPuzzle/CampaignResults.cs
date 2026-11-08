using System.Text;
using UnityEngine;

namespace Puzzle3D
{
    [DisallowMultipleComponent]
    public sealed class CampaignResults : MonoBehaviour
    {
        [SerializeField] string[] _mapIds =
        {
            "Map01",
            "Map02",
            "Map03",
            "Map04",
            "Map05",
            "Map06",
            "Map07",
            "Map08",
            "Map09"
        };

        public string BuildText()
        {
            var text = new StringBuilder();
            text.AppendLine("전체 결과");
            text.AppendLine("맵     실패   성공 명령   시간");
            for (int i = 0; i < _mapIds.Length; i++)
            {
                string mapId = _mapIds[i];
                if (!TryFind(mapId, out MapProgress.MapRecord record))
                {
                    text.AppendLine($"{mapId}   미플레이");
                    continue;
                }

                if (!record.Cleared)
                {
                    text.AppendLine($"{mapId}   {record.Failures}   미클리어");
                    continue;
                }

                text.AppendLine($"{mapId}   {record.Failures}   {record.ClearCommands}   {record.ClearSeconds:0.0}초");
            }

            return text.ToString().TrimEnd();
        }

        static bool TryFind(string mapId, out MapProgress.MapRecord record)
        {
            var records = MapProgress.Records;
            for (int i = 0; i < records.Count; i++)
            {
                if (records[i].MapId == mapId)
                {
                    record = records[i];
                    return true;
                }
            }

            record = default;
            return false;
        }
    }
}
