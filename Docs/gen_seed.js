const fs=require('fs');
const d=JSON.parse(fs.readFileSync('d:/SortSchedule/SortSchedule/seed_data.json','utf8'));

// Add windows for teachers with composite names (from CSV analysis):
// ThS. Nguyễn Thị Ngân, Kỹ sư Hoàng Tâm Anh - teaches Mon session 6 (13:00)
d.availableWindows.push({teacherName:"ThS. Nguyễn Thị Ngân, Kỹ sư Hoàng Tâm Anh",dayOfWeek:1,startTime:"12:00",endTime:"14:50"});

// ThS. Nguyễn Thị Ngân, Kỹ sư Ngô Đinh Bá - teaches Wed session 6 (13:00) & Fri session 8 (15:00)
d.availableWindows.push({teacherName:"ThS. Nguyễn Thị Ngân, Kỹ sư Ngô Đinh Bá",dayOfWeek:3,startTime:"12:00",endTime:"14:50"});
d.availableWindows.push({teacherName:"ThS. Nguyễn Thị Ngân, Kỹ sư Ngô Đinh Bá",dayOfWeek:5,startTime:"14:00",endTime:"16:50"});

// TS. Nguyễn Văn Tình - teaches Wed session 6 (13:00) and Sat
d.availableWindows.push({teacherName:"TS. Nguyễn Văn Tình (học từ tuần thứ 9, 30 tiết thực hành)",dayOfWeek:3,startTime:"12:00",endTime:"14:50"});
d.availableWindows.push({teacherName:"TS. Nguyễn Văn Tình (học từ tuần thứ 9, 30 tiết thực hành)",dayOfWeek:6,startTime:"07:00",endTime:"14:50"});

// TS. Vũ Hoàng Gia - teaches Wed session 3 (9:00) and Sat
d.availableWindows.push({teacherName:"TS. Vũ Hoàng Gia (học từ tuần thứ 9, 30 tiết thực hành)",dayOfWeek:3,startTime:"08:00",endTime:"10:50"});
d.availableWindows.push({teacherName:"TS. Vũ Hoàng Gia (học từ tuần thứ 9, 30 tiết thực hành)",dayOfWeek:6,startTime:"07:00",endTime:"14:50"});

// Also add missing guest teachers from 2024: TS. Vũ Tiến Dũng, TS. Phạm Đăng Hải, etc.
const extras=[
  {teacherName:"TS. Vũ Tiến Dũng",dayOfWeek:1,startTime:"12:00",endTime:"14:50"},
  {teacherName:"TS. Phạm Đăng Hải",dayOfWeek:2,startTime:"07:00",endTime:"14:50"},
  {teacherName:"TS. Nguyễn Hoàng Quân",dayOfWeek:4,startTime:"12:00",endTime:"14:50"},
  {teacherName:"TS. Nguyễn Thị Thúy Hằng",dayOfWeek:4,startTime:"12:00",endTime:"14:50"},
  {teacherName:"ThS. Vũ Minh Anh",dayOfWeek:3,startTime:"07:00",endTime:"09:50"},
  {teacherName:"PGS.TS. Nguyễn Thị An Hằng",dayOfWeek:4,startTime:"14:00",endTime:"16:50"},
  {teacherName:"TS. Lê Văn Giang",dayOfWeek:5,startTime:"14:00",endTime:"16:50"},
  {teacherName:"TS. Bùi Văn Đông",dayOfWeek:5,startTime:"14:00",endTime:"16:50"},
  {teacherName:"TS. Tạ Kim Nhung",dayOfWeek:1,startTime:"12:00",endTime:"14:50"},
  {teacherName:"TS. Tạ Kim Nhung",dayOfWeek:2,startTime:"12:00",endTime:"14:50"},
];
extras.forEach(e=>{
  if(!d.availableWindows.find(w=>w.teacherName===e.teacherName&&w.dayOfWeek===e.dayOfWeek))
    d.availableWindows.push(e);
});

// Verify: any guest still missing?
const guestNames=new Set(d.teachers.filter(t=>t.teacherType===1).map(t=>t.name));
const withWindow=new Set(d.availableWindows.map(w=>w.teacherName));
const missing=[...guestNames].filter(n=>!withWindow.has(n));
console.log(`Total windows: ${d.availableWindows.length}`);
if(missing.length>0){console.log('Still missing:');missing.forEach(n=>console.log('  - '+n));}
else console.log('✅ All guest teachers have windows!');

fs.writeFileSync('d:/SortSchedule/SortSchedule/seed_data.json',JSON.stringify(d,null,2),'utf8');
