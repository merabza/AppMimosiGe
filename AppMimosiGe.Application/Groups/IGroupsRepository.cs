using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGe.Application.Groups.Models;
using AppMimosiGeShared.Contracts.V1.Responses;
using MimosiGeCore.Domain.Models;

namespace AppMimosiGe.Application.Groups;

/// <summary>
///     ჯგუფების რეპოზიტორია. რეალიზაცია AppMimosiGe.Infrastructure-შია. საერთო ცნობარებს (წლები, საგნები, ზომები,
///     სტატუსები, ხელფასის სქემები) და მათ შემოწმებას მოსწავლეებისა და მასწავლებლების კონტრაქტების რეპოზიტორიები იძლევა
/// </summary>
public interface IGroupsRepository
{
    Task<GroupsRowsDataResponse> GetRowsData(GroupsListQuery query, CancellationToken cancellationToken = default);

    Task<GroupResponse?> GetOne(int grpId, CancellationToken cancellationToken = default);

    //შესაცვლელად ან წასაშლელად: ჯგუფი მასწავლებლებით, მოსწავლეებით და განრიგით, EF-ის თვალყურის დევნებით
    Task<Group?> GetForChange(int grpId, CancellationToken cancellationToken = default);

    Task<bool> GroupCodeExists(int academicYearId, string groupCode, int exceptGrpId,
        CancellationToken cancellationToken = default);

    //ჯგუფზე მიბმულია გაკვეთილი, ხელფასის სტრიქონის დეტალი ან მისი მოსწავლის გაკვეთილი
    Task<bool> IsInUse(int grpId, CancellationToken cancellationToken = default);

    //ჯგუფის მოსწავლის რომელიმე სტრიქონზე უკვე არის გაკვეთილი (LessonsByStudents)
    Task<bool> AnyStudentRowIsInUse(IReadOnlyCollection<int> gbsIds, CancellationToken cancellationToken = default);

    Task<bool> TeacherContractExists(int id, CancellationToken cancellationToken = default);
    Task<bool> StudentContractExists(int scId, CancellationToken cancellationToken = default);
    Task<bool> WeekDayExists(int id, CancellationToken cancellationToken = default);
    Task<bool> LessonStartTimeExists(int lstId, CancellationToken cancellationToken = default);
    Task<bool> RoomExists(int id, CancellationToken cancellationToken = default);

    //მასწავლებლის კონტრაქტის ხელფასის ძირითადი სქემა (SalarySchemaByHours); null, თუ კონტრაქტს სქემა არ აქვს
    Task<int?> GetDefaultSalarySchemeId(int teacherContractId, CancellationToken cancellationToken = default);

    //განრიგის დაწყების დრო (00:00-ის შესამოწმებლად, D181); null, თუ ასეთი დრო არ არის
    Task<TimeOnly?> GetLessonStartTime(int lstId, CancellationToken cancellationToken = default);

    //"გვარი სახელი / ნომერი"-თ დალაგებული, როგორც Access-ის ფორმის ჩამოსაშლელ სიებში
    Task<List<GroupTeacherContractLookupResponse>> GetTeacherContracts(CancellationToken cancellationToken = default);

    Task<List<GroupStudentContractLookupResponse>> GetStudentContracts(int academicYearId,
        CancellationToken cancellationToken = default);

    //Access-ის ფორმის რიგით: დღეები ID-ით, დროები ზრდადობით, ოთახები სახელით
    Task<List<LookupItemResponse>> GetWeekDays(CancellationToken cancellationToken = default);
    Task<List<LookupItemResponse>> GetLessonStartTimes(CancellationToken cancellationToken = default);
    Task<List<LookupItemResponse>> GetRooms(CancellationToken cancellationToken = default);

    //განრიგის დაწყების დროები ID-ით: მოთხოვნის განრიგი გაკვეთილების გენერატორის შემავალ მონაცემებად (D177) და
    //მასწავლებლებისა და მოსწავლეების დროების შესამოწმებლად (D178, D179)
    Task<Dictionary<int, TimeOnly>> GetLessonStartTimesById(CancellationToken cancellationToken = default);

    //მასწავლებლების დროების შესამოწმებლად (D178): ჯგუფები exceptGrpId-ის გარდა, სადაც ეს კონტრაქტები ასწავლის, მხოლოდ
    //ამ კონტრაქტების მასწავლებლის სტრიქონებით, ჯგუფის მთელი განრიგით და ყველა მოსწავლის პერიოდით (მეორე მხარე, D201)
    Task<List<GroupSchedule>> GetTeacherSchedules(IReadOnlyCollection<int> teacherContractIds, int exceptGrpId,
        CancellationToken cancellationToken = default);

    //მოსწავლეების დროების შესამოწმებლად (D179): ჯგუფები exceptGrpId-ის გარდა, სადაც ეს კონტრაქტები სწავლობს, მხოლოდ
    //ამ კონტრაქტების მოსწავლის სტრიქონებით, ჯგუფის მთელი განრიგით და ყველა მასწავლებლის პერიოდით (მეორე მხარე, D201)
    Task<List<GroupSchedule>> GetStudentSchedules(IReadOnlyCollection<int> studentContractIds, int exceptGrpId,
        CancellationToken cancellationToken = default);

    //ოთახების დროების შესამოწმებლად (D231): ჯგუფები exceptGrpId-ის გარდა, რომელთა განრიგშიც ეს ოთახებია, მხოლოდ ამ
    //ოთახების განრიგის სტრიქონებით და ყველა მასწავლებლისა და მოსწავლის პერიოდით
    Task<List<GroupRoomSchedule>> GetRoomSchedules(IReadOnlyCollection<int> roomIds, int exceptGrpId,
        CancellationToken cancellationToken = default);

    //მოსწავლეების "გვარი სახელი / ნომერი" კონტრაქტის ID-ით (შეცდომის ტექსტისთვის)
    Task<Dictionary<int, string>> GetStudentContractNames(IReadOnlyCollection<int> scIds,
        CancellationToken cancellationToken = default);

    //dirty ალმის დასაყენებლად, EF-ის თვალყურის დევნებით
    Task<List<StudentContract>> GetStudentContractsForChange(IReadOnlyCollection<int> scIds,
        CancellationToken cancellationToken = default);

    void Add(Group group);

    //ჯგუფი იშლება მასწავლებლების, მოსწავლეებისა და განრიგის სტრიქონებთან ერთად (ისინი ჯგუფს Restrict-ით ებმის)
    void Remove(Group group);

    void RemoveRows(GroupRemovedRows rows);
}
