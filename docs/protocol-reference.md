# YModbus Modbus 协议参考

本文档是 YModbus 的 Modbus 协议速查参考，用于指导库实现、桌面工具行为、测试用例和后续维护。内容按公开 Modbus 协议规则整理，不依赖任何第三方源码实现。

## 资料依据

建议长期以 Modbus Organization 的公开规范作为最终依据：

- MODBUS Application Protocol Specification V1.1b3。
- MODBUS over Serial Line Specification and Implementation Guide V1.02。
- MODBUS Messaging on TCP/IP Implementation Guide V1.0b。

本仓库实现、文档和测试应以协议行为为准，不复制其他项目的源码、注释、测试或文件结构。

## 基本通信模型

Modbus 是请求/响应协议。

- Master 或 Client 主动发送请求。
- Slave 或 Server 被动接收请求并返回响应。
- 一个请求由功能码决定访问哪类数据对象。
- 正常响应返回功能码和数据。
- 异常响应返回 `原功能码 + 0x80` 和异常码。
- 串口 CRC/LRC 错误、非本机地址、帧不完整等场景通常直接丢弃，不返回异常。

## PDU 与 ADU

PDU 是协议数据单元，与 TCP、RTU、ASCII 等传输形式无关。

```text
---------------+--------------------+
| Function Code | Data               |
| 1 byte        | 0..252 bytes       |
+---------------+--------------------+
```

PDU 最大长度为 253 字节。

ADU 是传输层完整报文：

| 形式 | ADU 组成 | 最大长度 |
| --- | --- | --- |
| Modbus RTU | Slave Address / Slave ID + PDU + CRC16 | 256 字节 |
| Modbus ASCII | `:` + ASCII(Slave Address / Slave ID + PDU + LRC) + CRLF | 513 字符 |
| Modbus TCP | MBAP Header + PDU | 260 字节 |

## 字节序

Modbus PDU 中的 16 位字段使用大端字节序，高字节在前。

常见大端字段：

- 起始地址。
- 数量。
- 寄存器值。
- MBAP Transaction ID。
- MBAP Protocol ID。
- MBAP Length。

RTU CRC 是例外。CRC16 计算结果作为 16 位数时，发送顺序是低字节在前、高字节在后。

## 数据模型

Modbus 定义四张逻辑数据表：

| 数据区 | 位宽 | 读写属性 | 常见引用号 | 常用功能码 |
| --- | --- | --- | --- | --- |
| Coils | 1 bit | 读写 | `0xxxx` | `01`, `05`, `0F` |
| Discrete Inputs | 1 bit | 只读 | `1xxxx` | `02` |
| Input Registers | 16 bit | 只读 | `3xxxx` | `04` |
| Holding Registers | 16 bit | 读写 | `4xxxx` | `03`, `06`, `10`, `16`, `17` |

这四张表在协议层是独立地址空间。即使 PDU 地址同为 `0`，也会因为功能码不同而访问不同数据区。

## 地址规则

Modbus PDU 地址从 `0` 开始。设备手册和上位机界面常见的 `40001`、`30001`、`10001`、`00001` 是给人看的引用号，不是报文里直接发送的地址。

常见换算：

| 人看的引用号 | 数据区 | PDU 地址 |
| --- | --- | --- |
| `00001` | Coil | `0` |
| `10001` | Discrete Input | `0` |
| `30001` | Input Register | `0` |
| `40001` | Holding Register | `0` |
| `40108` | Holding Register | `107` |

YModbus 桌面工具提供两种显示模式：

- Protocol address：显示 0-based PDU 地址。
- PLC address：显示常见 1-based 引用号。

显示模式不得改变实际发送的 PDU 地址。

## RTU

RTU ADU：

```text
+---------+----------+------+---------+
| Slave Address / Slave ID | Function | Data | CRC16   |
| 1 byte  | 1 byte   | N    | 2 bytes |
+---------+----------+------+---------+
```

地址规则：

| 地址 | 含义 |
| --- | --- |
| `0` | 广播地址，只适用于写操作，不返回响应 |
| `1..247` | 普通从站地址 |
| `248..255` | 保留 |

RTU 要点：

- CRC 输入为 Slave Address / Slave ID + PDU，不包含 CRC 字段本身。
- CRC 发送低字节在前。
- 从站收到 CRC 错误帧应丢弃。
- 从站收到非本机单播地址应丢弃。
- 广播写请求可执行但不响应。
- 广播读请求没有实际意义，应避免使用。

## ASCII

ASCII ADU：

```text
+-----+-------------------------------+------+
| ':' | ASCII(Slave Address / Slave ID + PDU + LRC)    | CRLF |
+-----+-------------------------------+------+
```

ASCII 要点：

- 每个二进制字节编码为两个十六进制 ASCII 字符。
- 帧以 `:` 开始，以 CRLF 结束。
- 使用 LRC 校验。
- 接收端可以容忍大小写十六进制字符。
- 与 RTU 相比效率较低，但对字符间隔更宽容。

## TCP

TCP ADU：

```text
+----------------+-------------+--------+----------+------+
| Transaction ID | Protocol ID | Length | Unit ID  | PDU  |
| 2 bytes        | 2 bytes     | 2      | 1 byte   | N    |
+----------------+-------------+--------+----------+------+
```

MBAP 字段：

| 字段 | 说明 |
| --- | --- |
| Transaction ID | 客户端生成，响应必须原样返回 |
| Protocol ID | Modbus TCP 固定为 `0` |
| Length | 后续字节数，即 Unit ID + PDU 长度 |
| Unit ID | 单元标识，常用于网关或逻辑从站 |

TCP 是字节流，不能假设一次 `Read` 就得到一帧完整 Modbus 报文。实现必须根据 MBAP Length 判断帧边界。

TCP 不包含 RTU CRC。完整性由 TCP/IP/Ethernet 层处理，Modbus 层重点校验 MBAP、Unit ID、功能码和 PDU 长度。

## 功能码数量限制

| 功能码 | 操作 | 标准数量范围 | 数据量 |
| --- | --- | --- | --- |
| `01` | Read Coils | `1..2000` bit | 响应最多 250 字节 bit 数据 |
| `02` | Read Discrete Inputs | `1..2000` bit | 响应最多 250 字节 bit 数据 |
| `03` | Read Holding Registers | `1..125` word | 响应最多 250 字节寄存器数据 |
| `04` | Read Input Registers | `1..125` word | 响应最多 250 字节寄存器数据 |
| `05` | Write Single Coil | 1 bit | 写入值只能为 `FF00` 或 `0000` |
| `06` | Write Single Register | 1 word | 2 字节 |
| `0F` | Write Multiple Coils | `1..1968` bit | 请求最多 246 字节 bit 数据 |
| `10` | Write Multiple Registers | `1..123` word | 请求最多 246 字节寄存器数据 |
| `16` | Mask Write Register | 1 holding register | AND mask + OR mask |
| `17` | Read/Write Multiple Registers | 读 `1..125`，写 `1..121` | 写最多 242 字节，读最多 250 字节 |

实际设备允许的数量可能小于标准上限。YModbus 应先执行标准上限和地址溢出校验，再根据本地数据区容量校验实际范围。

## Bit 打包规则

`01` 和 `02` 的响应，以及 `0F` 的写入数据，都按最低地址在 bit0 的规则打包。

```text
第一个对象 -> 第一个数据字节 bit0
第二个对象 -> 第一个数据字节 bit1
...
第八个对象 -> 第一个数据字节 bit7
第九个对象 -> 第二个数据字节 bit0
```

如果数量不是 8 的倍数，最后一个字节未使用的高位补 0。

## 写入字段校验

从站实现必须校验 Byte Count 和实际数据长度：

| 功能码 | Byte Count 规则 |
| --- | --- |
| `0F` | `(Quantity + 7) / 8` |
| `10` | `Quantity * 2` |
| `17` | `QuantityToWrite * 2` |

Byte Count 与数量不匹配时，应返回异常码 `03`。

`05` 写单线圈只接受：

| 值 | 含义 |
| --- | --- |
| `FF00` | ON |
| `0000` | OFF |

其他值应返回异常码 `03`，不应修改数据。

## 异常响应

异常响应 PDU：

```text
+-------------------------+----------------+
| Exception Function Code | Exception Code |
| 1 byte                  | 1 byte         |
+-------------------------+----------------+
```

异常功能码等于原功能码加 `0x80`。

常见异常码：

| 异常码 | 名称 | 常见触发场景 |
| --- | --- | --- |
| `01` | Illegal Function | 功能码不支持 |
| `02` | Illegal Data Address | 地址或地址区间非法 |
| `03` | Illegal Data Value | 数量、Byte Count 或写入值非法 |
| `04` | Server Device Failure | 服务端执行失败 |
| `05` | Acknowledge | 服务端已接受但需要较长时间处理 |
| `06` | Server Device Busy | 服务端忙 |
| `0A` | Gateway Path Unavailable | 网关路径不可用 |
| `0B` | Gateway Target Device Failed to Respond | 网关后端目标无响应 |

通常不返回异常响应的场景：

- RTU CRC 错误。
- ASCII LRC 错误。
- 串口非本机地址。
- 帧长度不足或帧边界错误。
- TCP Protocol ID 不是 `0`。
- TCP MBAP Length 与实际接收数据不匹配。

## 常见易错点

### 地址差 1

`40001` 是 Holding Register 的第一个引用号，对应 PDU 地址 `0`。不要把 `40001` 当成报文地址发送。

### 03 和 04 用错

`03` 访问 Holding Registers，通常对应 `4xxxx`。

`04` 访问 Input Registers，通常对应 `3xxxx`。

### Coil bit 顺序反了

读取或写入 bit 数据时，最低地址对象在 bit0，不在 bit7。

### RTU CRC 顺序反了

CRC16 计算值作为 16 位数时，发送顺序是低字节在前。

### TCP Length 算错

MBAP Length 是 Unit ID + PDU 的长度，不包含 Transaction ID、Protocol ID、Length 三个字段本身。

### Byte Count 不匹配

`0F`、`10`、`17` 都必须校验 Byte Count。字段不匹配时应拒绝请求。

### 非标准单 Coil 写入

`05` 的 ON 是 `FF00`，不是 `0001`。

## 安全边界

经典 Modbus RTU 和 Modbus TCP 不提供认证、加密、权限控制和防重放能力。Modbus TCP 不应直接暴露到公网。

实际部署时应使用：

- 隔离网络。
- 防火墙。
- VPN。
- 工业网关白名单。
- 专用安全协议或 Modbus Security/TLS。

YModbus 当前定位为本机和局域网测试工具，不提供安全隧道或访问控制。
