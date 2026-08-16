using System.Globalization;

namespace VisionPLC.CommonCore.Drivers.PlcDriver;

/// <summary>
/// Modbus Slave 点位配置文件加载器，负责把 CSV 点位表转换为统一 PLC 点位模型。
/// </summary>
public sealed class PlcPointMapLoader
{
    /// <summary>
    /// 从 CSV 文件加载点位表。
    /// </summary>
    public IReadOnlyDictionary<string, PlcPoint> LoadFromCsv(string filePath, int addressOffset = 0)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException("PLC 点位配置文件不存在。", filePath);
        }

        var lines = File.ReadAllLines(filePath);
        if (lines.Length <= 1)
        {
            throw new InvalidDataException("PLC 点位配置文件为空。");
        }

        var points = new Dictionary<string, PlcPoint>(StringComparer.OrdinalIgnoreCase);
        var usedAddresses = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (var index = 1; index < lines.Length; index++)
        {
            var line = lines[index].Trim();
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var columns = SplitCsvLine(line);
            if (columns.Count < 6)
            {
                throw new InvalidDataException($"PLC 点位配置第 {index + 1} 行字段不足：{line}");
            }

            var address = columns[0].Trim();
            var name = columns[1].Trim();
            var dataType = columns[2].Trim();
            var access = columns[3].Trim();
            var defaultValue = columns[4].Trim();
            var description = columns[5].Trim();

            if (!usedAddresses.Add(address))
            {
                throw new InvalidDataException($"PLC 点位地址重复：{address}");
            }

            if (points.ContainsKey(name))
            {
                throw new InvalidDataException($"PLC 点位名称重复：{name}");
            }

            var addressType = ResolveAddressType(address, dataType);
            var point = new PlcPoint(
                name,
                address,
                addressType,
                description,
                access.Contains("R", StringComparison.OrdinalIgnoreCase),
                access.Contains("W", StringComparison.OrdinalIgnoreCase),
                ParseDefaultValue(dataType, defaultValue),
                addressOffset);
            points.Add(name, point);
        }

        return points;
    }

    /// <summary>
    /// 返回内置点位表，保证没有 CSV 文件时仍可完成笔记本仿真。
    /// </summary>
    public static IReadOnlyDictionary<string, PlcPoint> CreateDefaultPointMap(int addressOffset = 0)
    {
        return new Dictionary<string, PlcPoint>(StringComparer.OrdinalIgnoreCase)
        {
            ["IncomingTrigger"] = new("IncomingTrigger", "00001", PlcAddressType.Coil, "来料触发", true, true, false, addressOffset),
            ["VisionBusy"] = new("VisionBusy", "00002", PlcAddressType.Coil, "视觉忙碌", true, true, false, addressOffset),
            ["VisionDone"] = new("VisionDone", "00003", PlcAddressType.Coil, "视觉完成", true, true, false, addressOffset),
            ["ResultOK"] = new("ResultOK", "00004", PlcAddressType.Coil, "OK 回写", true, true, false, addressOffset),
            ["ResultNG"] = new("ResultNG", "00005", PlcAddressType.Coil, "NG 回写", true, true, false, addressOffset),
            ["EmergencyStop"] = new("EmergencyStop", "00006", PlcAddressType.Coil, "急停输入", true, true, false, addressOffset),
            ["FaultReset"] = new("FaultReset", "00007", PlcAddressType.Coil, "故障复位", true, true, false, addressOffset),
            ["Heartbeat"] = new("Heartbeat", "00008", PlcAddressType.Coil, "心跳位", true, true, false, addressOffset),
            ["PartId"] = new("PartId", "40001", PlcAddressType.HoldingRegister, "工件编号", true, true, (ushort)0, addressOffset),
            ["RecipeId"] = new("RecipeId", "40002", PlcAddressType.HoldingRegister, "配方编号", true, true, (ushort)1, addressOffset),
            ["DefectCode"] = new("DefectCode", "40003", PlcAddressType.HoldingRegister, "缺陷代码", true, true, (ushort)0, addressOffset),
            ["AlarmCode"] = new("AlarmCode", "40004", PlcAddressType.HoldingRegister, "报警代码", true, true, (ushort)0, addressOffset),
            ["CycleTimeMs"] = new("CycleTimeMs", "40005", PlcAddressType.HoldingRegister, "检测节拍", true, true, (ushort)0, addressOffset),
            ["OkCount"] = new("OkCount", "40006", PlcAddressType.HoldingRegister, "OK 累计", true, true, (ushort)0, addressOffset),
            ["NgCount"] = new("NgCount", "40007", PlcAddressType.HoldingRegister, "NG 累计", true, true, (ushort)0, addressOffset),
            ["CameraIndex"] = new("CameraIndex", "40008", PlcAddressType.HoldingRegister, "相机索引", true, true, (ushort)0, addressOffset),
            ["ModelVersionMajor"] = new("ModelVersionMajor", "40009", PlcAddressType.HoldingRegister, "模型主版本", true, false, (ushort)1, addressOffset),
            ["ModelVersionMinor"] = new("ModelVersionMinor", "40010", PlcAddressType.HoldingRegister, "模型次版本", true, false, (ushort)0, addressOffset)
        };
    }

    private static PlcAddressType ResolveAddressType(string address, string dataType)
    {
        if (dataType.Equals("Coil", StringComparison.OrdinalIgnoreCase))
        {
            return PlcAddressType.Coil;
        }

        if (dataType.Equals("UInt16", StringComparison.OrdinalIgnoreCase) && address.StartsWith('4'))
        {
            return PlcAddressType.HoldingRegister;
        }

        if (address.StartsWith('1'))
        {
            return PlcAddressType.DiscreteInput;
        }

        if (address.StartsWith('3'))
        {
            return PlcAddressType.InputRegister;
        }

        throw new InvalidDataException($"无法识别 PLC 地址类型：Address={address}, DataType={dataType}");
    }

    private static object ParseDefaultValue(string dataType, string value)
    {
        if (dataType.Equals("Coil", StringComparison.OrdinalIgnoreCase))
        {
            return value == "1" || value.Equals("true", StringComparison.OrdinalIgnoreCase);
        }

        return ushort.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number)
            ? number
            : (ushort)0;
    }

    private static IReadOnlyList<string> SplitCsvLine(string line)
    {
        var result = new List<string>();
        var current = new List<char>();
        var inQuotes = false;

        foreach (var ch in line)
        {
            if (ch == '"')
            {
                inQuotes = !inQuotes;
                continue;
            }

            if (ch == ',' && !inQuotes)
            {
                result.Add(new string(current.ToArray()));
                current.Clear();
                continue;
            }

            current.Add(ch);
        }

        result.Add(new string(current.ToArray()));
        return result;
    }
}
