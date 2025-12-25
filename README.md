# 称重管理系统 (WeighingSystem) 说明文档

## 项目概述

称重管理系统是一个基于 WPF (Windows Presentation Foundation) 开发的桌面应用程序，用于管理产品称重、记录数据、打印标签以及统计分析。系统支持通过串口连接小称和大称设备，实现自动称重记录和标签打印功能。

## 技术架构

### 开发环境
- **框架**: .NET Framework 4.8
- **UI框架**: WPF (Windows Presentation Foundation)
- **架构模式**: MVVM (Model-View-ViewModel)
- **数据库**: SQLite
- **主要依赖包**:
  - CommunityToolkit.Mvvm (8.2.2) - MVVM工具包
  - LiveCharts.Wpf (0.9.7) - 图表库
  - System.Data.SQLite (1.0.118) - SQLite数据库支持
  - System.IO.Ports (7.0.0) - 串口通信
  - ZXing.Net (0.16.9) - 二维码生成

### 项目结构

```
WeighingSystem/
├── Models/              # 数据模型
│   ├── Product.cs              # 产品模型
│   ├── Customer.cs             # 客户模型
│   ├── SmallScaleRecord.cs     # 小称记录模型
│   └── LargeScaleRecord.cs     # 大称记录模型
├── ViewModels/         # 视图模型
│   ├── ProductViewModel.cs           # 产品管理视图模型
│   ├── WeighingViewModel.cs         # 称重视图模型
│   ├── StatisticsViewModel.cs       # 统计视图模型
│   └── SystemSettingsViewModel.cs   # 系统设置视图模型
├── Views/              # 视图界面
│   ├── ProductView.xaml             # 产品管理界面
│   ├── WeighingView.xaml            # 称重界面
│   ├── StatisticsView.xaml          # 统计查询界面
│   ├── SystemSettingsView.xaml      # 系统设置界面
│   ├── ProductDialogWindow.xaml     # 产品编辑对话框
│   ├── CustomerDialogWindow.xaml    # 客户编辑对话框
│   └── PrintPreviewWindow.xaml      # 打印预览窗口
├── Repositories/       # 数据访问层
│   ├── ProductRepository.cs         # 产品数据访问
│   ├── CustomerRepository.cs        # 客户数据访问
│   ├── SmallScaleRepository.cs      # 小称记录数据访问
│   ├── LargeScaleRepository.cs      # 大称记录数据访问
│   └── SettingsRepository.cs       # 系统设置数据访问
├── Services/           # 业务服务
│   ├── SerialPortService.cs        # 串口通信服务
│   ├── WeightParser.cs             # 重量数据解析服务
│   └── PrintService.cs             # 打印服务
├── Database/           # 数据库
│   └── DatabaseContext.cs          # 数据库上下文
├── Converters/         # 值转换器
│   ├── BoolToQualifiedConverter.cs
│   ├── BoolToStatusConverter.cs
│   ├── NullToVisibilityConverter.cs
│   └── StringContainsConverter.cs
├── MainWindow.xaml      # 主窗口
└── App.xaml            # 应用程序入口
```

## 核心功能模块

### 1. 基础数据管理 (ProductView)

**功能描述**: 管理产品和客户的基础信息

**主要功能**:
- **产品管理**:
  - 添加、编辑、删除产品信息
  - 产品字段包括：
    - 产品编号 (ProductNumber)
    - 产品名称 (ProductName)
    - 重量范围最小值 (WeightMin) - 单位：克(g)
    - 重量范围最大值 (WeightMax) - 单位：克(g)
    - 负责人 (PersonInCharge)
  - 支持分页显示，默认每页20条记录

- **客户管理**:
  - 添加、编辑、删除客户信息
  - 客户字段包括：
    - 订单编号 (OrderNumber)
    - 客户名称 (CustomerName)
    - 产地 (Origin)
    - 公司 (Company)
  - 支持分页显示，默认每页20条记录

### 2. 称重打标 (WeighingView)

**功能描述**: 实时称重、自动记录小称数据、确认大称重量并打印标签

**主要功能**:

#### 小称功能
- **实时显示**: 通过串口实时接收并显示小称重量数据
- **自动记录**: 
  - 选择产品后，系统自动记录每次接收到的重量数据
  - 根据产品设置的重量范围自动判断是否合格
  - 记录包含：重量值、合格状态、称重时间、原始重量字符串
- **记录管理**:
  - 按产品筛选显示记录（只显示当前选中产品的记录）
  - 支持分页浏览，默认每页20条
  - 支持删除记录
  - 显示记录的合格/不合格状态

#### 大称功能
- **实时显示**: 通过串口实时接收并显示大称重量数据（单位：Kg）
- **确认并打印**:
  - 选择产品和客户
  - 输入装箱数量、箱号、第几箱、总箱数等信息
  - 输入订单号、负责人、备注等信息
  - 选择标签日期
  - 点击"确认重量"按钮后：
    1. 根据产品重量范围和数量计算总重量范围（产品重量范围 × 数量，单位转换为Kg）
    2. 判断总重量是否在范围内，标记合格/不合格
    3. 保存记录到数据库
    4. 自动打印标签
    5. 显示打印状态提示（成功/失败）
- **记录管理**:
  - 显示所有大称记录（不按产品筛选）
  - 支持分页浏览，默认每页20条
  - 支持删除记录

#### 基础信息输入
- 客户选择（下拉框）
- 产品选择（下拉框）
- 订单号 (OrderNumber)
- 第几箱 (BoxNumber)
- 总箱数 (TotalBoxes)
- 数量 (Quantity)
- 箱号 (CaseNo)
- 标签日期 (WeighDate)
- 备注 (Remarks)
- 负责人 (PersonInCharge)

### 3. 统计查询 (StatisticsView)

**功能描述**: 查询和统计称重记录数据，生成统计图表

**主要功能**:
- **查询条件**:
  - 开始日期 (StartDate)
  - 结束日期 (EndDate)
  - 产品名称筛选（支持"全部"选项）

- **统计信息**:
  - 总记录数 (TotalCount)
  - 良品数量 (QualifiedCount)
  - 不良品数量 (UnqualifiedCount)
  - 良品率 (QualifiedRate) - 百分比显示

- **数据展示**:
  - **饼图**: 使用 LiveCharts 显示良品/不良品比例
  - **小称记录表格**: 
    - 分页显示查询结果
    - 显示：产品名称、重量、合格状态、称重时间等
  - **大称记录表格**:
    - 分页显示查询结果
    - 显示：产品名称、总重量、数量、合格状态、称重时间等
    - 支持打印预览功能（选择记录后可预览标签）

### 4. 系统参数 (SystemSettingsView)

**功能描述**: 配置串口和打印机设置

**主要功能**:
- **小称串口设置**:
  - 选择串口（自动检测可用串口）
  - 连接/断开串口
  - 显示连接状态
  - 自动保存串口名称和连接状态

- **大称串口设置**:
  - 选择串口（自动检测可用串口）
  - 连接/断开串口
  - 显示连接状态
  - 自动保存串口名称和连接状态

- **打印机设置**:
  - 选择打印机（自动检测已安装的打印机）
  - 显示打印机连接状态
  - 自动保存打印机名称
  - 定时检查打印机状态（每5秒）

## 数据库设计

### 数据表结构

#### Products (产品表)
```sql
CREATE TABLE Products (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    ProductNumber TEXT,              -- 产品编号
    ProductName TEXT NOT NULL,       -- 产品名称
    WeightMin REAL,                  -- 重量范围最小值(克)
    WeightMax REAL,                  -- 重量范围最大值(克)
    PersonInCharge TEXT,             -- 负责人
    CustomerName TEXT,               -- 客户名称
    Remarks TEXT,                    -- 备注
    CreateTime DATETIME DEFAULT CURRENT_TIMESTAMP
)
```

#### Customers (客户表)
```sql
CREATE TABLE Customers (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    OrderNumber TEXT,                -- 订单编号
    CustomerName TEXT,               -- 客户名称
    Origin TEXT,                     -- 产地
    Company TEXT,                    -- 公司
    CreateTime DATETIME DEFAULT CURRENT_TIMESTAMP
)
```

#### SmallScaleRecords (小称记录表)
```sql
CREATE TABLE SmallScaleRecords (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    ProductId INTEGER,                -- 产品ID（外键）
    ProductName TEXT,                -- 产品名称
    Weight REAL NOT NULL,            -- 重量(克)
    CorrectedWeight REAL,            -- 修正重量
    IsQualified INTEGER NOT NULL,    -- 是否合格(0/1)
    WeighTime DATETIME NOT NULL,     -- 称重时间
    CorrectedTime DATETIME,         -- 修正时间
    OriginalWeight TEXT,             -- 原始重量字符串
    FOREIGN KEY (ProductId) REFERENCES Products(Id)
)
```

#### LargeScaleRecords (大称记录表)
```sql
CREATE TABLE LargeScaleRecords (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    ProductId INTEGER,               -- 产品ID（外键）
    ProductName TEXT,                -- 产品名称
    TotalWeight REAL NOT NULL,       -- 总重量(Kg)
    CorrectedWeight REAL,            -- 修正重量
    IsQualified INTEGER NOT NULL,    -- 是否合格(0/1)
    WeighTime DATETIME NOT NULL,     -- 称重时间
    CorrectedTime DATETIME,         -- 修正时间
    OriginalWeight TEXT,            -- 原始重量字符串
    Quantity INTEGER,                -- 装箱数量
    CaseNo TEXT,                     -- 箱号
    OrderNumber TEXT,                -- 订单号
    CustomerName TEXT,               -- 客户名称
    Company TEXT,                    -- 公司
    BoxNumber TEXT,                  -- 第几箱
    TotalBoxes TEXT,                 -- 总箱数
    Remarks TEXT,                    -- 备注
    LabelDate DATETIME,              -- 标签日期
    PersonInCharge TEXT,             -- 负责人
    FOREIGN KEY (ProductId) REFERENCES Products(Id)
)
```

#### Settings (系统设置表)
```sql
CREATE TABLE Settings (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    SettingKey TEXT UNIQUE NOT NULL, -- 设置键
    SettingValue TEXT                 -- 设置值
)
```

**设置项说明**:
- `SmallScaleMin` / `SmallScaleMax`: 小称重量范围（已废弃，使用产品表中的范围）
- `LargeScaleMin` / `LargeScaleMax`: 大称重量范围（已废弃，使用产品表中的范围）
- 串口名称和打印机名称通过 SettingKey 存储

### 数据库文件
- 数据库文件: `WeighingSystem.db` (SQLite)
- 位置: 应用程序运行目录
- 初始化: 首次运行时自动创建数据库和表结构

## 串口通信

### 串口配置
- **波特率**: 9600
- **数据位**: 8
- **校验位**: None
- **停止位**: One

### 数据格式处理
- **小称数据**: 
  - 单位：克(g)
  - 自动解析数字格式（支持整数和小数）
  - 每次接收到数据自动记录（需先选择产品）

- **大称数据**:
  - 单位：千克(Kg)
  - 自动解析数字格式（支持三位小数）
  - 仅显示，需手动确认后保存和打印

### 数据解析
- 使用 `WeightParser` 服务解析串口接收的原始数据
- 支持十六进制字符串转换（自动检测）
- 支持多种数据格式（带符号、小数点等）

## 打印功能

### 标签规格
- **尺寸**: 100mm × 60mm
- **方向**: 纵向
- **分辨率**: 根据打印机DPI自动调整（最小600 DPI）

### 标签内容
标签包含以下信息（中日双语）：
1. **品番 Parts No.**: 产品编号
2. **品名 Parts Name**: 产品名称
3. **数量 Qty**: 装箱数量
4. **個口 Package**: 第几箱/总箱数
5. **日付 Date**: 标签日期
6. **重量 Weight**: 总重量（Kg）
7. **ケースNo Case No.**: 箱号
8. **担当 in Charge**: 负责人
9. **注文No Order No.**: 订单号
10. **得意先 Customer**: 客户名称
11. **生産国 Country**: MADE IN CHINA
12. **会社 Company**: 公司名称
13. **備考 Note**: 备注
14. **二维码 (QR Code)**: 包含所有关键信息的二维码

### 二维码内容
二维码数据格式（分号分隔）：
```
产品编号;产品名称;数量;包装信息;日期;重量;箱号;负责人;订单号;客户;生产国;公司;备注
```

### 打印服务
- 使用 `PrintService` 服务处理打印
- 支持图形化打印（使用 GDI+ 绘制）
- 支持打印预览功能
- 自动处理中文字体和日文字体显示
- 支持字体自适应（根据内容长度自动调整字体大小）

## 使用流程

### 初始设置
1. 打开"系统参数"页面
2. 选择小称串口并连接
3. 选择大称串口并连接
4. 选择打印机（系统会自动检测状态）

### 日常使用流程

#### 小称称重
1. 进入"称重打标"页面
2. 在"产品"下拉框中选择要称重的产品
3. 系统自动接收小称数据并显示当前重量
4. 每次接收到新数据时，系统自动记录（包含重量、合格状态、时间）
5. 可在下方表格中查看历史记录
6. 可以删除不需要的记录

#### 大称称重和打印
1. 进入"称重打标"页面
2. 选择客户和产品
3. 输入装箱信息：
   - 数量（必填）
   - 箱号
   - 第几箱/总箱数
   - 订单号
   - 负责人
   - 标签日期
   - 备注
4. 系统实时显示大称重量
5. 点击"确认重量"按钮：
   - 系统计算总重量范围并判断是否合格
   - 保存记录到数据库
   - 自动打印标签
   - 显示打印状态
6. 可在下方表格中查看历史记录
7. 可以删除不需要的记录

#### 查询统计
1. 进入"统计查询"页面
2. 选择查询日期范围
3. 选择产品名称（或选择"全部"）
4. 点击"查询"按钮
5. 查看统计信息和图表
6. 浏览小称和大称记录表格
7. 选择大称记录可进行打印预览

## 技术特点

### MVVM架构
- 使用 CommunityToolkit.Mvvm 实现 MVVM 模式
- ViewModel 负责业务逻辑和数据绑定
- View 只负责界面展示
- Model 表示数据实体

### 数据访问层
- Repository 模式封装数据访问逻辑
- 使用 SQLite 作为本地数据库
- 支持分页查询，提高大数据量下的性能
- 自动处理数据库迁移（通过 ALTER TABLE）

### 串口通信
- 异步数据接收
- 数据缓冲区处理（处理分片数据）
- 支持十六进制和ASCII格式
- 自动重连机制（通过设置保存连接状态）

### 打印服务
- 高分辨率图形绘制
- 自适应字体大小
- 支持中文字体和日文字体
- 二维码生成和嵌入

## 注意事项

1. **数据库备份**: 定期备份 `WeighingSystem.db` 文件，防止数据丢失

2. **串口占用**: 确保串口未被其他程序占用，否则无法连接

3. **打印机设置**: 
   - 确保打印机已正确安装驱动
   - 打印机名称必须与系统设置中的名称完全一致
   - 系统每5秒自动检查打印机状态

4. **重量单位**:
   - 小称数据单位：克(g)
   - 大称数据单位：千克(Kg)
   - 产品重量范围单位：克(g)
   - 大称判断时会自动转换单位

5. **产品选择**: 
   - 小称自动记录需要先选择产品
   - 大称确认需要先选择产品和输入数量

6. **标签打印**: 
   - 打印失败时，记录仍会保存到数据库
   - 可以在统计查询页面重新预览和打印

## 系统要求

- **操作系统**: Windows 7 或更高版本
- **.NET Framework**: 4.8 或更高版本
- **内存**: 建议 2GB 以上
- **硬盘空间**: 至少 100MB 可用空间
- **串口**: 需要可用的串口（COM端口）
- **打印机**: 支持 Windows 打印系统的打印机

## 开发说明

### 编译和运行
1. 使用 Visual Studio 2019 或更高版本打开 `WeighingSystem.sln`
2. 还原 NuGet 包
3. 编译项目（Debug 或 Release）
4. 运行 `WeighingSystem.exe`

### 数据库初始化
- 首次运行时会自动创建数据库文件
- 如果数据库文件已存在，会检查表结构并自动添加缺失的列

### 调试
- 使用 `System.Diagnostics.Debug.WriteLine` 输出调试信息
- 可在 Visual Studio 输出窗口查看调试信息

## 更新日志

### 当前版本功能
- ✅ 产品管理（增删改查）
- ✅ 客户管理（增删改查）
- ✅ 小称实时称重和自动记录
- ✅ 大称实时称重和标签打印
- ✅ 统计查询和图表展示
- ✅ 串口通信配置
- ✅ 打印机配置和状态监控
- ✅ 打印预览功能
- ✅ 分页显示优化
- ✅ 数据持久化（SQLite）

## 许可证

本项目为内部使用软件，版权归开发者所有。

---

**最后更新**: 2024年
**版本**: 1.0
