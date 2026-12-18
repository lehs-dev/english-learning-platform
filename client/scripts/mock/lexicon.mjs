import { sample } from './speech.mjs';

// Infinitive, past, participle and Vietnamese gloss. Slashes separate accepted variants.
const verbs = `set set set đặt
arise arose arisen phát sinh
awake awoke/awaked awoken/awaked thức giấc
be was/were been thì, là, ở
bear bore borne/born chịu đựng, sinh
beat beat beaten đánh, đánh bại
become became become trở thành
begin began begun bắt đầu
bend bent bent uốn cong
bet bet/betted bet/betted đặt cược
bind bound bound buộc, ràng buộc
bite bit bitten cắn
bleed bled bled chảy máu
blow blew blown thổi
break broke broken làm vỡ
breed bred bred nuôi, gây giống
bring brought brought mang đến
broadcast broadcast/broadcasted broadcast/broadcasted phát sóng
build built built xây dựng
burn burnt/burned burnt/burned đốt cháy
burst burst burst nổ tung
buy bought bought mua
cast cast cast ném, phân vai
catch caught caught bắt, đón
choose chose chosen chọn
cling clung clung bám chặt
come came come đến
cost cost cost có giá
creep crept crept bò, trườn
cut cut cut cắt
deal dealt dealt xử lý, chia bài
dig dug dug đào
do did done làm
draw drew drawn vẽ, kéo
dream dreamt/dreamed dreamt/dreamed mơ
drink drank drunk uống
drive drove driven lái xe
eat ate eaten ăn
fall fell fallen rơi, ngã
feed fed fed cho ăn
feel felt felt cảm thấy
fight fought fought chiến đấu
find found found tìm thấy
flee fled fled chạy trốn
fling flung flung ném mạnh
fly flew flown bay
forbid forbade forbidden cấm
forget forgot forgotten quên
forgive forgave forgiven tha thứ
freeze froze frozen đóng băng
get got got/gotten nhận, có được
give gave given cho, tặng
go went gone đi
grow grew grown lớn lên, trồng
hang hung hung treo
have had had có
hear heard heard nghe
hide hid hidden giấu
hit hit hit đánh trúng
hold held held cầm, giữ
hurt hurt hurt làm đau
keep kept kept giữ
kneel knelt/kneeled knelt/kneeled quỳ
know knew known biết
lay laid laid đặt nằm
lead led led dẫn dắt
lean leant/leaned leant/leaned nghiêng, tựa
leap leapt/leaped leapt/leaped nhảy vọt
learn learnt/learned learnt/learned học
leave left left rời đi
lend lent lent cho mượn
let let let cho phép
lie lay lain nằm
light lit/lighted lit/lighted thắp sáng
lose lost lost mất, thua
make made made làm, tạo ra
mean meant meant có nghĩa là
meet met met gặp
pay paid paid trả tiền
put put put đặt, để
quit quit/quitted quit/quitted từ bỏ
read read read đọc
ride rode ridden cưỡi, đi xe
ring rang rung reo, gọi điện
rise rose risen tăng, mọc lên
run ran run chạy
say said said nói
see saw seen nhìn thấy
seek sought sought tìm kiếm
sell sold sold bán
send sent sent gửi
shake shook shaken lắc
shine shone/shined shone/shined chiếu sáng
shoot shot shot bắn
show showed shown/showed cho xem
shrink shrank/shrunk shrunk co lại
shut shut shut đóng
sing sang sung hát
sink sank/sunk sunk chìm
sit sat sat ngồi
sleep slept slept ngủ
slide slid slid trượt
smell smelt/smelled smelt/smelled ngửi, có mùi
speak spoke spoken nói
speed sped/speeded sped/speeded tăng tốc
spell spelt/spelled spelt/spelled đánh vần
spend spent spent tiêu, dành thời gian
spill spilt/spilled spilt/spilled làm đổ
spin spun spun xoay
spit spat/spit spat/spit nhổ
split split split chia tách
spoil spoilt/spoiled spoilt/spoiled làm hỏng
spread spread spread lan rộng
spring sprang/sprung sprung bật lên
stand stood stood đứng
steal stole stolen lấy trộm
stick stuck stuck dính
sting stung stung chích
stink stank/stunk stunk bốc mùi
strike struck struck/stricken đánh, đình công
swear swore sworn thề
sweep swept swept quét
swim swam swum bơi
swing swung swung đung đưa
take took taken lấy, mang đi
teach taught taught dạy
tear tore torn xé
tell told told kể, bảo
think thought thought nghĩ
throw threw thrown ném
understand understood understood hiểu
wake woke/waked woken/waked thức dậy
wear wore worn mặc, đeo
win won won chiến thắng
write wrote written viết
withdraw withdrew withdrawn rút lại
withstand withstood withstood chịu đựng
wind wound wound quấn, lên dây
weave wove woven dệt
weep wept wept khóc
wring wrung wrung vắt
undertake undertook undertaken đảm nhận
undergo underwent undergone trải qua
upset upset upset làm buồn, làm đảo lộn
overcome overcame overcome vượt qua
overhear overheard overheard tình cờ nghe được
overtake overtook overtaken vượt, đuổi kịp
misunderstand misunderstood misunderstood hiểu nhầm
mistake mistook mistaken nhầm lẫn
mislead misled misled dẫn dắt sai
foresee foresaw foreseen thấy trước
forecast forecast/forecasted forecast/forecasted dự báo
forgo forwent forgone từ bỏ
forsake forsook forsaken từ bỏ, ruồng bỏ
bid bid bid trả giá
beset beset beset gây khó khăn
befall befell befallen xảy đến
behold beheld beheld trông thấy
dive dived/dove dived lặn
dwell dwelt/dwelled dwelt/dwelled cư trú
fit fit/fitted fit/fitted vừa vặn
grind ground ground nghiền
input input/inputted input/inputted nhập dữ liệu
knit knitted/knit knitted/knit đan
mow mowed mown/mowed cắt cỏ
plead pleaded/pled pleaded/pled khẩn khoản, biện hộ
prove proved proven/proved chứng minh
rid rid rid loại bỏ
saw sawed sawn/sawed cưa
sew sewed sewn/sewed may
shave shaved shaved/shaven cạo
shed shed shed rụng, trút bỏ
sling slung slung quăng, đeo
slink slunk slunk lẻn đi
slit slit slit rạch
sow sowed sown/sowed gieo hạt
strive strove/strived striven/strived phấn đấu
stride strode stridden sải bước
string strung strung xâu chuỗi
swell swelled swollen/swelled sưng lên
thrive thrived/throve thrived/thriven phát triển mạnh
tread trod trodden/trod giẫm lên
undo undid undone tháo, hoàn tác
outdo outdid outdone vượt trội
outgrow outgrew outgrown lớn quá cỡ
outrun outran outrun chạy nhanh hơn
outshine outshone outshone nổi trội hơn
outsell outsold outsold bán chạy hơn
overdo overdid overdone làm quá mức
overeat overate overeaten ăn quá nhiều
overpay overpaid overpaid trả quá nhiều
overrun overran overrun tràn ngập
oversee oversaw overseen giám sát
oversleep overslept overslept ngủ quên
overspend overspent overspent tiêu quá mức
overthrow overthrew overthrown lật đổ
overwrite overwrote overwritten ghi đè
rebuild rebuilt rebuilt xây lại
redo redid redone làm lại
remake remade remade làm lại, dựng lại
repay repaid repaid trả lại
reread reread reread đọc lại
resell resold resold bán lại
reset reset reset đặt lại
retake retook retaken thi lại, chiếm lại
rewrite rewrote rewritten viết lại
rewind rewound rewound tua lại
retell retold retold kể lại
rethink rethought rethought suy nghĩ lại
rerun reran rerun chạy lại, phát lại
resend resent resent gửi lại
mishear misheard misheard nghe nhầm
misread misread misread đọc sai, hiểu sai
misspell misspelt/misspelled misspelt/misspelled đánh vần sai
offset offset offset bù đắp
underpay underpaid underpaid trả công thấp
undercut undercut undercut bán rẻ hơn
underlie underlay underlain làm nền tảng
uphold upheld upheld duy trì, ủng hộ
withhold withheld withheld giữ lại
unwind unwound unwound thư giãn, tháo cuộn
unfreeze unfroze unfrozen làm tan băng
unbend unbent unbent duỗi thẳng
foretell foretold foretold tiên đoán
handwrite handwrote handwritten viết tay
babysit babysat babysat trông trẻ
proofread proofread proofread đọc soát
test-drive test-drove test-driven lái thử
daydream daydreamed/daydreamt daydreamed/daydreamt mơ mộng
interweave interwove interwoven đan xen
outbid outbid outbid trả giá cao hơn
override overrode overridden gạt bỏ
underwrite underwrote underwritten bảo lãnh
redraw redrew redrawn vẽ lại
sneak sneaked/snuck sneaked/snuck lẻn`;
// Form, part of speech, example, affix meaning and example translation.
const examples = `re- verb reset lại|đặt lại
un- adjective unfair trái nghĩa, không|không công bằng
in- adjective inactive không|không hoạt động
im- adjective impossible không|không thể
il- adjective illegal không|bất hợp pháp
ir- adjective irregular không|bất quy tắc
dis- verb disagree ngược lại, không|không đồng ý
mis- verb misunderstand sai|hiểu nhầm
pre- verb prepay trước|trả trước
post- adjective postwar sau|sau chiến tranh
over- verb overcook quá mức|nấu quá chín
under- verb underpay dưới mức|trả công thấp
inter- adjective international giữa, liên kết|quốc tế
sub- noun subway bên dưới|tàu điện ngầm
super- noun supermarket lớn, vượt mức|siêu thị
trans- adjective transatlantic xuyên qua|xuyên Đại Tây Dương
anti- adjective antisocial chống, trái với|phản xã hội
co- noun coworker cùng|đồng nghiệp
de- verb defrost đảo ngược, loại bỏ|rã đông
non- adjective nonverbal không|phi ngôn ngữ
auto- noun autobiography tự, tự mình|tự truyện
bi- adjective bilingual hai|song ngữ
multi- adjective multicultural nhiều|đa văn hóa
semi- noun semicircle một nửa|nửa đường tròn
micro- noun microscope rất nhỏ|kính hiển vi
ex- noun ex-president trước đây|cựu tổng thống
-er noun teacher người làm một việc|giáo viên
-or noun actor người làm một việc|diễn viên
-ist noun artist người hoạt động trong một lĩnh vực|nghệ sĩ
-ian noun musician người thuộc ngành nghề|nhạc sĩ
-ee noun employee người nhận hành động|nhân viên
-ess noun lioness giống cái|sư tử cái
-ism noun tourism hoạt động, hệ tư tưởng|du lịch
-ity noun ability tính chất, trạng thái|khả năng
-ness noun kindness phẩm chất|lòng tốt
-ment noun development quá trình hoặc kết quả|sự phát triển
-tion noun education hành động hoặc quá trình|giáo dục
-sion noun decision hành động hoặc kết quả|quyết định
-ation noun preparation quá trình|sự chuẩn bị
-ance noun importance tính chất hoặc tình trạng|tầm quan trọng
-ence noun difference trạng thái hoặc tính chất|sự khác biệt
-ship noun friendship quan hệ hoặc địa vị|tình bạn
-hood noun childhood thời kỳ hoặc trạng thái|tuổi thơ
-dom noun freedom trạng thái hoặc phạm vi|sự tự do
-ry noun bakery nơi làm việc|tiệm bánh
-age noun marriage trạng thái, quá trình|hôn nhân
-th noun growth kết quả hoặc tính chất|sự tăng trưởng
-ure noun closure hành động hoặc kết quả|sự đóng cửa
-able adjective readable có thể|dễ đọc
-ible adjective visible có thể|nhìn thấy được
-al adjective natural thuộc về|tự nhiên
-ful adjective useful có, đầy|hữu ích
-less adjective careless thiếu, không có|bất cẩn
-ous adjective dangerous mang tính chất|nguy hiểm
-ive adjective active có khuynh hướng|năng động
-ic adjective historic liên quan đến|có ý nghĩa lịch sử
-ical adjective musical thuộc về|thuộc âm nhạc
-ish adjective childish giống, hơi|trẻ con
-y adjective rainy có nhiều|có mưa
-ly adverb slowly theo cách|một cách chậm rãi
-ward adverb homeward theo hướng|về nhà
-wise adverb clockwise theo hướng, theo cách|theo chiều kim đồng hồ
-en verb widen làm cho trở nên|mở rộng
-ify verb simplify làm cho trở nên|đơn giản hóa
-ize verb modernize làm cho trở nên|hiện đại hóa
-ise verb organise tạo thành, thực hiện|tổ chức
-ate verb activate làm cho, gây ra|kích hoạt
-ing noun swimming hoạt động|việc bơi lội
-ed adjective interested ở trạng thái|quan tâm
-ant noun assistant người thực hiện|trợ lý
-ent noun student người thực hiện|học sinh
-proof adjective waterproof có khả năng chống|chống thấm nước`;

export function lexicon(db) {
  const words = new Map(db.words.map(w => [w.headword, w]));
  function entry(headword, partOfSpeech, shortMeaningVi) {
    if (words.has(headword)) return words.get(headword);
    const wordId =
      headword === 'put' ? '52' : headword === 'reset' ? '53' : db.id();
    const item = {
      wordId,
      headword,
      shortMeaningVi,
      partsOfSpeech: [partOfSpeech],
      displayLevel: null,
      ipaUk: null,
      ipaUs: null,
      explanationVi: null,
      audioUkId: sample(db, headword, 'UK', true),
      audioUsId: sample(db, headword, 'US', true),
      groups: [],
      forms: [],
      family: [],
      collocations: [],
      affixes: [],
    };
    db.words.push(item);
    words.set(headword, item);
    return item;
  }
  db.verbs = verbs.split('\n').map(row => {
    const [infinitive, past, participle, ...meaning] = row.split(' ');
    const meaningVi = meaning.join(' '),
      pastSimple = past.split('/'),
      pastParticiple = participle.split('/');
    const w = entry(infinitive, 'verb', meaningVi);
    if (infinitive !== 'set') {
      w.forms.push(
        { label: 'Quá khứ đơn', form: pastSimple.join(', ') },
        { label: 'Quá khứ phân từ', form: pastParticiple.join(', ') }
      );
    }
    return {
      wordId: w.wordId,
      infinitive,
      pastSimple,
      pastParticiple,
      meaningVi,
    };
  });
  db.affixes = examples.split('\n').map((row, i) => {
    const [source, vi] = row.split('|');
    const [form, pos, headword, ...meaning] = source.split(' ');
    const affix = {
      affixId: String(i + 1),
      kind: form.startsWith('-') ? 'Suffix' : 'Prefix',
      form,
      meaningVi: meaning.join(' '),
    };
    const example = entry(headword, pos, vi);
    example.affixes.push(affix);
    example.explanationVi =
      'Trong từ “' +
      headword +
      '”, ' +
      form +
      ' mang nghĩa “' +
      affix.meaningVi +
      '”.';
    return affix;
  });
  words.get('reset').family = [
    {
      partOfSpeech: 'verb',
      words: [{ wordId: '51', headword: 'set', meaningVi: 'đặt' }],
    },
  ];
}
