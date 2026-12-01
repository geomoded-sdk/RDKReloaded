#pragma once

#include "rdk/types.h"

namespace rdk {

enum class MetadataState { Missing, Local, Verified };

struct MetadataRecord {
    std::string library_id;
    std::string display_title;
    std::string cover_path;
    std::vector<std::string> categories;
    MetadataState state;
};

class IMetadataStore {
public:
    virtual ~IMetadataStore() {}
    virtual bool get(const std::string& library_id, MetadataRecord* metadata) const = 0;
    virtual bool put(const MetadataRecord& metadata, std::string* error) = 0;
};

class InMemoryMetadataStore : public IMetadataStore {
public:
    bool get(const std::string& library_id, MetadataRecord* metadata) const override;
    bool put(const MetadataRecord& metadata, std::string* error) override;
private:
    std::vector<MetadataRecord> records_;
};

class MetadataPipeline {
public:
    // Returns local metadata if it exists; otherwise returns a clearly missing placeholder using the discovered filename.
    MetadataRecord associate(const LibraryEntry& entry, const IMetadataStore& store) const;
};

} // namespace rdk
