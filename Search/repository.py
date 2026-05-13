import requests
import re
from langdetect import detect
from elasticsearch import Elasticsearch
language = detect("Hello, how are you?")
# Initialize Elasticsearch client
es = Elasticsearch("http://localhost:9200")
index_name = "fashion_products_with_synonyms"

def translate_text_with_mymemory(text, source_language, target_language="en"):
    """Translate text from the source language to the target language using MyMemory API."""
    url = "https://api.mymemory.translated.net/get"
    params = {
        "q": text,
        "langpair": f"{source_language}|{target_language}",
        "mt": 1,  # Enable machine translation (default is 1)
        "key": "06778a5375be99faffe8"  # Your API key here
    }

    response = requests.get(url, params=params)
    
    if response.status_code == 200:
        result = response.json()
        translated_text = result["responseData"]["translatedText"]
        
        # Loại bỏ ký tự đặc biệt (dấu ngoặc kép, khoảng trắng thừa, ký tự không mong muốn)
        translated_text = re.sub(r'[^\w\s]', '', translated_text).strip()
        
        return translated_text
    else:
        raise Exception(f"Translation error: {response.status_code} - {response.text}")

def get_random_products(size=20):
    """Get 20 random products from Elasticsearch."""
    query = {
        "size": size,
        "query": {
            "match_all": {}  # Search for all products
        }
    }
    response = es.search(index=index_name, body=query)
    return [hit["_source"] for hit in response["hits"]["hits"]]

def search_similar_images(vector, top_k=20, exclude_id=None):
    """Search for similar images based on the vector, excluding a specific product (if any)."""
    query = {
        "knn": {
            "field": "imageFeature",
            "query_vector": vector,
            "k": top_k,
            "num_candidates": 100,
        }
    }
    response = es.search(index=index_name, body={"query": query})
    results = [hit["_source"] for hit in response["hits"]["hits"]]
    
    # Exclude product if exclude_id is provided
    if exclude_id:
        results = [res for res in results if res["id"] != exclude_id]
        
    return results

def search_by_keywords(keywords, size=20, target_language="en"):
    """Search for products by keywords with optimized relevance and accuracy."""
    # # Translate keywords if necessary
    language = detect(keywords)
    if(language != "en"):
        translated_keywords = translate_text_with_mymemory(keywords, source_language=language, target_language=target_language)
    # # Perform search with the translated keywords
    query = {
        "size": size,
        "query": {
            "multi_match": {
                "query": translated_keywords,
                "type": "best_fields",
                "fields": [
                    "productDisplayName^3",  # Boost for product name
                    "keywords^2",             # Boost for keywords
                    "articleType",            # Boost for article type
                    "baseColour",             
                    "usage", 
                    "season"
                ],
                "fuzziness": "AUTO",  # Automatically adjust fuzziness for fuzzy query
                "prefix_length": 2,   # Limit prefix length for fuzzy search
                "operator": "and"     # Search with AND operator to improve accuracy
            }
        },
        "highlight": {
            "fields": {
                "productDisplayName": {},
                "keywords": {},
            }
        }
    }

    # Execute query
    response = es.search(index=index_name, body=query)

    # Print all results for checking
    print("Search results: ")
    for hit in response["hits"]["hits"]:
        print(f"ID: {hit['_id']}")
        print(f"Product Display Name: {hit['_source'].get('productDisplayName', 'No product name available')}")
        print(f"Keywords: {hit['_source'].get('keywords', 'No keywords available')}")
        print(f"Highlight: {hit.get('highlight', 'No highlight available')}")
        print("-" * 50)

    # Process results
    hits = response["hits"]["hits"]
    results = [hit["_source"] for hit in hits]

    # Recreate results with highlighted matches
    for hit in hits:
        if 'highlight' in hit:
            for field in hit['highlight']:
                hit["_source"][field] = hit['highlight'][field]
    
    return results
