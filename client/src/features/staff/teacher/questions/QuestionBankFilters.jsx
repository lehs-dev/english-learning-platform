import { FilterSelect } from '../../../../shared/ui/FilterSelect.jsx';
import { SearchField } from '../../../../shared/ui/SearchField.jsx';
import { questionLevels } from './questionBankDefinitions.js';

export function QuestionBankFilters({ bank, includeArchived }) {
  return (
    <div className="v6-toolbar">
      <SearchField
        value={bank.query}
        onChange={bank.setQuery}
        placeholder="Tìm theo câu hỏi"
      />
      <FilterSelect
        title="Lọc theo trình độ"
        value={bank.level}
        onChange={bank.setLevel}
        items={questionLevels}
      />
      {includeArchived && (
        <label>
          <input
            type="checkbox"
            checked={bank.archived}
            onChange={event => bank.setArchived(event.target.checked)}
          />{' '}
          Đã lưu trữ
        </label>
      )}
    </div>
  );
}
