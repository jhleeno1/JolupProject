$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$out=Join-Path $PSScriptRoot '소프트웨어특강2_11주차_실습보고서_안성범.docx'
function Esc([string]$s){[System.Security.SecurityElement]::Escape($s)}
function Para([string]$s,[string]$style='Normal') { '<w:p><w:pPr><w:pStyle w:val="'+$style+'"/></w:pPr><w:r><w:t xml:space="preserve">'+(Esc $s)+'</w:t></w:r></w:p>' }
function Tbl($headers,$rows){
 $n=$headers.Count; $width=[int](9638/$n)
 $s='<w:tbl><w:tblPr><w:tblW w:w="9638" w:type="dxa"/><w:tblLayout w:type="fixed"/><w:tblBorders>'
 foreach($edge in @('top','left','bottom','right','insideH','insideV')){$s+='<w:'+$edge+' w:val="single" w:sz="4" w:color="B8C4D0"/>'}
 $s+='</w:tblBorders><w:tblCellMar><w:top w:w="95" w:type="dxa"/><w:left w:w="100" w:type="dxa"/><w:bottom w:w="95" w:type="dxa"/><w:right w:w="100" w:type="dxa"/></w:tblCellMar></w:tblPr><w:tblGrid>'
 for($i=0;$i -lt $n;$i++){$s+='<w:gridCol w:w="'+$width+'"/>'};$s+='</w:tblGrid>'
 $all=@(,$headers)+$rows; $idx=0
 foreach($row in $all){$s+='<w:tr><w:trPr><w:cantSplit/>';if($idx -eq 0){$s+='<w:tblHeader/>'};$s+='</w:trPr>'
 foreach($cell in $row){$s+='<w:tc><w:tcPr><w:tcW w:w="'+$width+'" w:type="dxa"/>';if($idx -eq 0){$s+='<w:shd w:fill="E8EEF4"/>'};$s+='</w:tcPr>'+(Para $cell 'TableText')+'</w:tc>'};$s+='</w:tr>';$idx++}
 $s+='</w:tbl>';return $s
}
$b=Para '소프트웨어특강2 Portfolio Upgrade Project' 'Subtitle'
$b+=Para '11주차 주간 실습 보고서' 'Title'
$b+=Tbl @('이름 및 학번','희망 직무','대상 프로젝트 및 작성일') @(@('안성범 / 21017104','게임 클라이언트 개발자','JolupProject / 2026.11.13'))
$b+=Para '실습 주제' 'Heading1'
$b+=Para '졸업전시회를 바탕으로 한 튜토리얼 및 게임 그래픽 연출 개선'
$b+=Para '졸업전시회를 계기로 게임을 처음 접하는 사용자의 이해와 플레이 경험을 개선하는 작업을 진행하였다. 튜토리얼을 추가하고, 노말 에너미의 피격·수비·공격 모션과 상점 및 리워드의 그래픽 연출을 보완하였다.'
$b+=Para '1. 이번 주 계획 대비 실제 수행 결과' 'Heading1'
$b+=Tbl @('기존 계획','실제 수행 결과','계획 대비 판단') @(@('이전 주에 정리한 구조적 취약점의 재현과 개선을 진행한다.','튜토리얼, 노말 에너미 전투 모션, 상점 및 리워드 그래픽 연출을 추가하였다.','졸업전시회를 바탕으로 사용자 안내와 시각적 표현의 개선을 우선하였다. 구조 개선 과제는 후속 작업으로 유지한다.'))
$b+=Para '2. 실제 수행 작업 및 Evidence' 'Heading1'
$b+=Tbl @('수행 작업','수행 내용 및 결과','첨부할 Evidence') @(
 @('튜토리얼 추가','처음 플레이하는 사용자가 게임 진행 방법을 이해할 수 있도록 안내를 추가하였다.','튜토리얼 화면 및 진행 영상'),
 @('노말 에너미 피격 모션','적이 공격받았을 때의 반응을 시각적으로 표현하였다.','피격 전후 화면 또는 영상'),
 @('노말 에너미 수비 모션','적의 수비 행동을 구분할 수 있도록 모션을 추가하였다.','수비 상황 화면 또는 영상'),
 @('노말 에너미 공격 모션','적의 공격 행동이 화면에 드러나도록 모션을 추가하였다.','공격 동작 영상'),
 @('상점 및 리워드 연출','상점 이용과 보상 획득 과정의 그래픽 연출을 보완하였다.','상점 및 보상 화면 또는 영상'))
$b+='<w:p><w:r><w:br w:type="page"/></w:r></w:p>'
$b+=Para '3. Test / Verification' 'Heading1'
$b+=Tbl @('검증 항목','검증 방법 및 조건','결과 기록','확보할 Evidence') @(
 @('튜토리얼 진행','안내 표시와 튜토리얼 종료 후 게임 진행 연결을 확인한다.','기능 추가 완료. 세부 실행 결과 기록 필요.','시작부터 종료까지의 진행 영상'),
 @('적 전투 모션','피격·수비·공격 상황의 모션 출력과 종료 후 다음 행동으로의 전환을 확인한다.','모션 추가 완료. 상황별 동작 검증 기록 필요.','각 상황의 전투 영상'),
 @('상점 및 리워드 연출','연출 표시 중 선택과 진행이 정상적으로 가능한지 확인한다.','연출 추가 완료. 조작 및 진행 검증 기록 필요.','상점 이용 및 보상 선택 영상'))
$b+=Para '4. AI 활용 기록' 'Heading1'
$b+=Para 'AI 결과보다 본인의 판단과 검증을 기록한다.'
$b+=Tbl @('AI 활용 작업','AI가 제안·생성한 내용','본인의 검토 및 채택 기준','최종 검증') @(
 @('보고서 작성 보조','수행 내용을 양식에 맞게 분류하고, 개선 목적과 후속 검증 항목을 정리하였다.','실제로 수행한 튜토리얼, 전투 모션, 상점·리워드 연출 개선에 해당하는 내용을 활용한다.','제출 전에 작업 내역과 대조하고 실제 화면 및 검증 기록을 첨부한다.'))
$b+=Para '5. 주요 문제 및 Engineering Decision' 'Heading1'
$b+=Tbl @('개선 과제 및 원인 가설','대안과 선택한 결정','결과 및 남은 한계') @(
 @('신규 사용자를 위한 안내 보완. 개발자에게 익숙한 진행 방식이 처음 접하는 사용자에게는 명확하지 않을 수 있다.','별도 설명문 제공과 게임 내 안내를 비교하여, 플레이 중 확인할 수 있는 튜토리얼을 추가하였다.','튜토리얼 추가 완료. 설명의 길이와 이해도 점검이 필요하다.'),
 @('전투 행동의 구분 강화. 표현이 부족하면 피격·수비·공격 상황을 파악하기 어려울 수 있다.','텍스트 안내 강화와 행동별 표현을 비교하여, 상태를 직접 보여주는 전투 모션을 추가하였다.','모션 추가 완료. 출력 시점과 전환의 자연스러움을 점검한다.'),
 @('상점 및 보상 과정의 표현 보완. 기능뿐 아니라 이용 과정과 결과를 전달하는 시각적 표현이 필요하다.','기존 화면 유지보다 그래픽 연출 보완을 선택하여 상점과 리워드에 적용하였다.','연출 추가 완료. 가독성과 조작 흐름을 추가 확인한다.'))
$b+='<w:p><w:r><w:br w:type="page"/></w:r></w:p>'
$b+=Para '6. 다음 주 Action Plan' 'Heading1'
$b+=Tbl @('다음 주 목표','구체적으로 수행할 작업','확보할 Evidence') @(
 @('튜토리얼 사용성 점검','처음 플레이하는 사용자가 안내를 따라 진행할 수 있는지 확인하고 이해하기 어려운 설명을 수정한다.','플레이 기록 및 수정 전후 화면'),
 @('전투 모션 및 연출 검증','각 모션의 출력 시점과 전환을 확인하고, 상점·보상 연출이 조작을 방해하는지 점검한다.','상황별 영상 및 발견 문제·수정 내역'),
 @('포트폴리오 개선 과정 정리','졸업전시회를 바탕으로 추가한 기능을 개선 목적, 구현 내용, 결과 순서로 정리한다.','변경 전후 비교 자료 및 시연 영상'))
$b+=Para '7. 제출 전 Self-Check' 'Heading1'
foreach($s in @('☑ 계획과 실제 수행 결과를 비교하였다.','☐ 실제로 확인 가능한 Evidence를 첨부하였다.','☐ Test / Verification의 실행 결과를 기록하였다.','☐ AI 작성 내용을 실제 작업 내역과 대조하였다.','☑ 작업 우선순위를 변경한 이유를 기록하였다.','☑ 다음 주 Action Plan을 구체적으로 작성하였다.')){$b+=Para $s}
$b+='<w:sectPr><w:pgSz w:w="11906" w:h="16838"/><w:pgMar w:top="1000" w:right="1134" w:bottom="1000" w:left="1134" w:header="500" w:footer="500"/></w:sectPr>'
$doc='<?xml version="1.0" encoding="UTF-8" standalone="yes"?><w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"><w:body>'+$b+'</w:body></w:document>'
$styles='<?xml version="1.0" encoding="UTF-8"?><w:styles xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"><w:docDefaults><w:rPrDefault><w:rPr><w:rFonts w:ascii="Malgun Gothic" w:hAnsi="Malgun Gothic" w:eastAsia="맑은 고딕"/><w:sz w:val="20"/><w:lang w:val="ko-KR"/></w:rPr></w:rPrDefault><w:pPrDefault><w:pPr><w:spacing w:after="120" w:line="280" w:lineRule="auto"/></w:pPr></w:pPrDefault></w:docDefaults><w:style w:type="paragraph" w:default="1" w:styleId="Normal"><w:name w:val="Normal"/></w:style><w:style w:type="paragraph" w:styleId="Title"><w:name w:val="Title"/><w:pPr><w:spacing w:after="240"/><w:keepNext/></w:pPr><w:rPr><w:b/><w:sz w:val="34"/><w:color w:val="000000"/></w:rPr></w:style><w:style w:type="paragraph" w:styleId="Subtitle"><w:name w:val="Subtitle"/><w:rPr><w:sz w:val="22"/></w:rPr></w:style><w:style w:type="paragraph" w:styleId="Heading1"><w:name w:val="heading 1"/><w:pPr><w:keepNext/><w:spacing w:before="220" w:after="140"/><w:outlineLvl w:val="0"/></w:pPr><w:rPr><w:b/><w:sz w:val="25"/></w:rPr></w:style><w:style w:type="paragraph" w:styleId="TableText"><w:name w:val="Table Text"/><w:pPr><w:spacing w:after="40" w:line="260" w:lineRule="auto"/></w:pPr><w:rPr><w:sz w:val="19"/></w:rPr></w:style></w:styles>'
$parts=@{
'[Content_Types].xml'='<?xml version="1.0"?><Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/word/document.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"/><Override PartName="/word/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.styles+xml"/></Types>'
'_rels/.rels'='<?xml version="1.0"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="word/document.xml"/></Relationships>'
'word/document.xml'=$doc
'word/styles.xml'=$styles
'word/_rels/document.xml.rels'='<?xml version="1.0"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/></Relationships>'
}
$fs=[IO.File]::Open($out,[IO.FileMode]::Create);$zip=[IO.Compression.ZipArchive]::new($fs,[IO.Compression.ZipArchiveMode]::Create)
foreach($k in $parts.Keys){[xml]$check=$parts[$k];$e=$zip.CreateEntry($k);$sw=[IO.StreamWriter]::new($e.Open(),[Text.UTF8Encoding]::new($false));$sw.Write($parts[$k]);$sw.Dispose()};$zip.Dispose();$fs.Dispose()
Write-Output $out
Write-Output ('Tables: '+([regex]::Matches($doc,'<w:tbl>').Count))
